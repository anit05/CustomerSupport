import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';

import { AIConversation, AIConversationMessage } from '../../models/ai-conversation.model';
import { AIConversationsService } from '../../services/ai-conversations.service';
import { AIConversationStreamingService } from '../../services/ai-conversation-streaming.service';
import { NoticeComponent } from '../../../../shared/components/notice/notice.component';
import { messageFromError } from '../../../../shared/utils/http-error-message';

type Action = 'create' | 'normal' | 'stream' | 'delete' | null;

@Component({
  selector: 'app-ai-conversations',
  standalone: true,
  imports: [FormsModule, DatePipe, RouterLink, NoticeComponent],
  templateUrl: './ai-conversations.component.html'
})
export class AIConversationsComponent implements OnInit, OnDestroy {
  private readonly conversationsApi = inject(AIConversationsService);
  private readonly streamingApi = inject(AIConversationStreamingService);

  // Display all conversations owned by the signed-in user.
  readonly conversations = signal<AIConversation[]>([]);
  readonly selectedId = signal<string | null>(null);
  readonly selectedConversation = computed(() =>
    this.conversations().find(x => x.conversationId === this.selectedId()) ?? null
  );

  // Stored messages are always returned in their original SequenceNumber order.
  readonly messages = signal<AIConversationMessage[]>([]);
  readonly loadingList = signal(true);
  readonly loadingMessages = signal(false);
  readonly action = signal<Action>(null);
  readonly busy = computed(() => this.action() !== null);
  readonly error = signal('');
  readonly success = signal('');

  // The pending text appears immediately, but it is not labeled as saved.
  readonly pendingQuestion = signal('');
  readonly streamingText = signal('');
  readonly streamingStarted = signal(false);

  newTitle = '';
  question = '';

  private streamController: AbortController | null = null;
  private disposed = false;

  ngOnInit(): void {
    void this.loadConversations();
  }

  ngOnDestroy(): void {
    // Navigating away closes the active HTTP streaming request.
    this.disposed = true;
    this.streamController?.abort();
  }

  async loadConversations(): Promise<void> {
    this.loadingList.set(true);
    try {
      const sessions = await firstValueFrom(this.conversationsApi.list());
      if (this.disposed) {
        return;
      }
      this.conversations.set(sessions);

      // Preserve the selected conversation if it still exists.
      const current = this.selectedId();
      if (current && sessions.some(s => s.conversationId === current)) {
        return;
      }
      const first = sessions[0]?.conversationId ?? null;
      this.selectedId.set(first);
      if (first) {
        await this.reloadMessages(first);
      } else {
        this.messages.set([]);
      }
    } catch (error) {
      if (!this.disposed) {
        this.error.set(messageFromError(error));
      }
    } finally {
      if (!this.disposed) {
        this.loadingList.set(false);
      }
    }
  }

  async openConversation(conversationId: string): Promise<void> {
    if (this.busy() || this.selectedId() === conversationId) {
      return;
    }
    this.clearNotices();
    this.selectedId.set(conversationId);
    await this.reloadMessages(conversationId);
  }

  async createConversation(): Promise<void> {
    if (this.busy()) {
      return;
    }
    this.clearNotices();
    if (this.newTitle.length > 150) {
      this.error.set('Conversation title cannot exceed 150 characters.');
      return;
    }

    this.action.set('create');
    try {
      const created = await firstValueFrom(this.conversationsApi.create(this.newTitle));
      if (this.disposed) {
        return;
      }
      this.newTitle = '';
      this.conversations.update(sessions => [created, ...sessions]);
      this.selectedId.set(created.conversationId);
      this.messages.set([]);
      this.success.set('Conversation created. You can send a normal or streaming message.');
    } catch (error) {
      if (!this.disposed) {
        this.error.set(messageFromError(error));
      }
    } finally {
      if (!this.disposed) {
        this.action.set(null);
      }
    }
  }

  async deleteConversation(): Promise<void> {
    const conversationId = this.selectedId();
    if (!conversationId || this.busy()) {
      return;
    }
    if (!window.confirm('Delete this conversation and all its messages?')) {
      return;
    }
    this.clearNotices();
    this.action.set('delete');
    try {
      await firstValueFrom(this.conversationsApi.delete(conversationId));
      if (this.disposed) {
        return;
      }
      const remaining = this.conversations().filter(x => x.conversationId !== conversationId);
      this.conversations.set(remaining);
      const next = remaining[0]?.conversationId ?? null;
      this.selectedId.set(next);
      this.messages.set([]);
      this.success.set('Conversation deleted.');
      if (next) {
        await this.reloadMessages(next);
      }
    } catch (error) {
      if (!this.disposed) {
        this.error.set(messageFromError(error));
      }
    } finally {
      if (!this.disposed) {
        this.action.set(null);
      }
    }
  }

  async sendNormal(): Promise<void> {
    const request = this.beginSend('normal');
    if (!request) {
      return;
    }

    try {
      // This endpoint returns one complete ApiResponse<AIChatReplyResponseDTO>.
      await firstValueFrom(this.conversationsApi.sendNormal(request.id, request.message));
      if (this.disposed) {
        return;
      }
      await this.reloadMessages(request.id);
      await this.refreshConversationList();
      this.success.set('Normal AI response generated and saved.');
    } catch (error) {
      if (!this.disposed) {
        this.error.set(messageFromError(error));
        await this.reloadMessages(request.id); // Check what the server actually saved.
      }
    } finally {
      this.finishSend();
    }
  }

  async sendStreaming(): Promise<void> {
    const request = this.beginSend('stream');
    if (!request) {
      return;
    }

    const controller = new AbortController();
    this.streamController = controller;

    try {
      // This is a POST with JWT and a streaming text/event-stream response.
      // The fetch-based service parses events that can span network chunks.
      await this.streamingApi.stream(
        request.id,
        request.message,
        event => {
          if (this.disposed) {
            return;
          }
          if (event.name === 'started') {
            this.streamingStarted.set(true);
          }
          if (event.name === 'text-chunk') {
            // Append each fragment to the same on-screen AI reply.
            this.streamingText.update(text => text + (event.data.text ?? ''));
          }
        },
        controller.signal
      );

      // Only the completed event means the database save succeeded.
      // Reload history so the final UI contains real saved records.
      if (this.disposed) {
        return;
      }
      await this.reloadMessages(request.id);
      await this.refreshConversationList();
      this.success.set('Streaming AI response completed and saved.');
    } catch (error) {
      if (!this.disposed) {
        const cancelled = controller.signal.aborted;
        this.error.set(cancelled
          ? 'Streaming cancelled. Checking the saved conversation history.'
          : `${messageFromError(error)} Check conversation history to confirm what was saved.`);
        // A partial SSE text is NOT automatically a saved conversation message.
        await this.reloadMessages(request.id);
      }
    } finally {
      this.streamController = null;
      this.finishSend();
    }
  }

  cancelStreaming(): void {
    // AbortController stops browser fetch and signals the API RequestAborted.
    this.streamController?.abort();
  }

  private beginSend(mode: 'normal' | 'stream'): { id: string; message: string } | null {
    const id = this.selectedId();
    const message = this.question.trim();
    if (!id || this.busy()) {
      return null;
    }
    this.clearNotices();
    if (message.length < 2 || message.length > 4000) {
      this.error.set('Enter a message between 2 and 4000 characters.');
      return null;
    }

    this.question = '';
    this.pendingQuestion.set(message);
    this.streamingText.set('');
    this.streamingStarted.set(false);
    this.action.set(mode);
    return { id, message };
  }

  private finishSend(): void {
    if (!this.disposed) {
      this.pendingQuestion.set('');
      this.streamingText.set('');
      this.streamingStarted.set(false);
      this.action.set(null);
    }
  }

  private async reloadMessages(conversationId: string): Promise<void> {
    this.loadingMessages.set(true);
    try {
      const history = await firstValueFrom(this.conversationsApi.messages(conversationId));
      if (!this.disposed && this.selectedId() === conversationId) {
        this.messages.set([...history].sort((a, b) => a.sequenceNumber - b.sequenceNumber));
      }
    } catch (error) {
      if (!this.disposed && this.selectedId() === conversationId) {
        this.error.set(messageFromError(error));
      }
    } finally {
      if (!this.disposed && this.selectedId() === conversationId) {
        this.loadingMessages.set(false);
      }
    }
  }

  private async refreshConversationList(): Promise<void> {
    try {
      const sessions = await firstValueFrom(this.conversationsApi.list());
      if (!this.disposed) {
        this.conversations.set(sessions);
      }
    } catch {
      // Messages have already loaded; next navigation refreshes the list.
    }
  }

  private clearNotices(): void {
    this.error.set('');
    this.success.set('');
  }
}
