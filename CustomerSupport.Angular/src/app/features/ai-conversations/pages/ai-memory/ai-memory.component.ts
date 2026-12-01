import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AIConversationsService } from '../../services/ai-conversations.service';
import { AIUserMemory } from '../../models/ai-conversation.model';
import { NoticeComponent } from '../../../../shared/components/notice/notice.component';
import { messageFromError } from '../../../../shared/utils/http-error-message';

@Component({
  selector: 'app-ai-memory',
  standalone: true,
  imports: [FormsModule, DatePipe, RouterLink, NoticeComponent],
  templateUrl: './ai-memory.component.html'
})
export class AIMemoryComponent implements OnInit {
  private readonly api = inject(AIConversationsService);

  readonly memories = signal<AIUserMemory[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly success = signal('');

  memoryKey = '';
  memoryValue = '';
  allowInChat = false;

  ngOnInit(): void {
    void this.load();
  }

  async load(): Promise<void> {
    this.loading.set(true);
    try {
      this.memories.set(await firstValueFrom(this.api.listMemories()));
    } catch (error) {
      this.error.set(messageFromError(error));
    } finally {
      this.loading.set(false);
    }
  }

  edit(memory: AIUserMemory): void {
    // Reuse the same form to update an existing MemoryKey.
    this.memoryKey = memory.memoryKey;
    this.memoryValue = memory.memoryValue;
    this.allowInChat = memory.allowInChat;
    this.error.set('');
    this.success.set('');
  }

  async save(): Promise<void> {
    if (this.saving()) {
      return;
    }
    const key = this.memoryKey.trim();
    const value = this.memoryValue.trim();
    this.error.set('');
    this.success.set('');
    if (key.length < 2 || key.length > 80 || !value || value.length > 1000) {
      this.error.set('Enter a key (2–80 characters) and a value (1–1000 characters).');
      return;
    }

    this.saving.set(true);
    try {
      await firstValueFrom(this.api.saveMemory(key, value, this.allowInChat));
      this.clearForm();
      await this.load();
      this.success.set('Preference saved. Eligible preferences can be used across conversations.');
    } catch (error) {
      this.error.set(messageFromError(error));
    } finally {
      this.saving.set(false);
    }
  }

  async remove(memoryKey: string): Promise<void> {
    if (this.saving() || !window.confirm(`Delete the preference "${memoryKey}"?`)) {
      return;
    }
    this.error.set('');
    this.success.set('');
    this.saving.set(true);
    try {
      await firstValueFrom(this.api.deleteMemory(memoryKey));
      await this.load();
      this.success.set('Preference deleted.');
    } catch (error) {
      this.error.set(messageFromError(error));
    } finally {
      this.saving.set(false);
    }
  }

  clearForm(): void {
    this.memoryKey = '';
    this.memoryValue = '';
    this.allowInChat = false;
  }
}
