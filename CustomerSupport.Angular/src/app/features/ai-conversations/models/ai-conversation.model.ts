/** Existing Chapter 5.1 API contracts. No new backend DTOs are required. */
export interface AIConversation {
  conversationId: string;
  title: string;
  createdAt: string;
  lastActivityAtUtc: string;
}

export interface AIConversationMessage {
  sequenceNumber: number;
  role: string;
  content: string;
  createdAt: string;
}

export interface AIChatReply {
  conversationId: string;
  answer: string;
  provider: string;
  model: string | null;
  inputTokens: number | null;
  outputTokens: number | null;
}

export interface AIUserMemory {
  memoryKey: string;
  memoryValue: string;
  allowInChat: boolean;
  expiresAtUtc: string | null;
}

/** JSON data inside the custom SSE event sent by the Chapter 5.2 API. */
export interface AIStreamingPayload {
  type?: string;
  text?: string;
  conversationId?: string;
  provider?: string;
  model?: string | null;
  message?: string;
}

export type AIStreamingEventName = 'started' | 'text-chunk' | 'completed' | 'error';

export interface AIStreamingEvent {
  name: AIStreamingEventName;
  data: AIStreamingPayload;
}
