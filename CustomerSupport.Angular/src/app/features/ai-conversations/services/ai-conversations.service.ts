import { Injectable, inject } from '@angular/core';
import { ApiClientService } from '../../../core/http/services/api-client.service';
import { AIChatReply, AIConversation, AIConversationMessage, AIUserMemory } from '../models/ai-conversation.model';

/** Normal JSON endpoints from Chapter 5.1, including explicit user memory. */
@Injectable({ providedIn: 'root' })
export class AIConversationsService {
  private readonly api = inject(ApiClientService);
  private readonly conversationsUrl = 'api/ai/conversations';

  list() {
    // Retrieve ALL conversations belonging to the authenticated user.
    return this.api.get<AIConversation[]>(this.conversationsUrl);
  }

  create(title: string) {
    // Title is optional in the Web API; use the default if blank.
    return this.api.post<AIConversation>(this.conversationsUrl, { title: title.trim() || null });
  }

  messages(conversationId: string) {
    // Retrieve ALL stored messages ordered by SequenceNumber.
    return this.api.get<AIConversationMessage[]>(`${this.conversationsUrl}/${conversationId}/messages`);
  }

  sendNormal(conversationId: string, message: string) {
    // Normal request waits for the full AI answer before returning JSON.
    return this.api.post<AIChatReply>(`${this.conversationsUrl}/${conversationId}/messages`, { message });
  }

  delete(conversationId: string) {
    // The API validates ownership and cascades deletion of messages.
    return this.api.deleteNoContent(`${this.conversationsUrl}/${conversationId}`);
  }

  listMemories() {
    return this.api.get<AIUserMemory[]>('api/ai/memory');
  }

  saveMemory(memoryKey: string, memoryValue: string, allowInChat: boolean) {
    return this.api.put<AIUserMemory>('api/ai/memory', { memoryKey, memoryValue, allowInChat });
  }

  deleteMemory(memoryKey: string) {
    return this.api.deleteNoContent(`api/ai/memory/${encodeURIComponent(memoryKey)}`);
  }
}
