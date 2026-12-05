import { Injectable, inject } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../../../core/auth/services/auth.service';
import { API_BASE_URL } from '../../../core/config/api.config';
import { AIStreamingEvent, AIStreamingEventName, AIStreamingPayload } from '../models/ai-conversation.model';

/**
 * Fetch is used rather than HttpClient because we need to read each SSE fragment
 * from the HTTP response as it arrives. EventSource cannot POST a JSON body
 * and does not support an arbitrary JWT Authorization header.
 */
@Injectable({ providedIn: 'root' })
export class AIConversationStreamingService {
  private readonly auth = inject(AuthService);

  async stream(
    conversationId: string,
    message: string,
    onEvent: (event: AIStreamingEvent) => void,
    signal: AbortSignal
  ): Promise<void> {
    // If the saved access token is almost expired, refresh BEFORE streaming.
    // Refreshing after the SSE response has begun would interrupt the stream.
    if (this.auth.accessTokenExpiresSoon()) {
      await this.refreshOrThrow();
    }

    // A browser fetch() call does not pass through Angular's HttpInterceptor.
    // We attach the JWT ourselves, and retry once after a 401 response.
    let response = await this.openStream(conversationId, message, signal);
    if (response.status === 401 && !signal.aborted) {
      await this.refreshOrThrow();
      response = await this.openStream(conversationId, message, signal);
    }

    if (!response.ok) {
      // Before streaming starts the API returns normal JSON error responses.
      const status = response.status;
      let errorMessage = `Streaming request failed (${status}).`;
      try {
        const json = await response.json() as { message?: string; title?: string; errors?: string[] };
        errorMessage = json.message || json.errors?.join(', ') || json.title || errorMessage;
      } catch {
        // The HTTP status above is still a useful error message.
      }
      if (status === 401) {
        this.auth.clear();
        errorMessage = 'Your session has expired. Please sign in again.';
      }
      throw new Error(errorMessage);
    }

    if (!response.headers.get('content-type')?.toLowerCase().includes('text/event-stream')) {
      throw new Error('The server did not return an SSE response. Check the streaming endpoint.');
    }

    if (!response.body) {
      throw new Error('This browser did not provide a readable streaming response.');
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder();
    let buffer = '';
    let completed = false;

    try {
      while (true) {
        // Each read returns the next available network bytes, not necessarily
        // one complete SSE event. Hence we must collect incomplete data.
        const part = await reader.read();
        if (part.done) {
          break;
        }
        buffer += decoder.decode(part.value, { stream: true });

        // SSE events end with a blank line. Handle LF and CRLF delimiters.
        // Keep the last incomplete event in buffer for the next read().
        let boundary = /\r?\n\r?\n/.exec(buffer);
        while (boundary) {
          const block = buffer.slice(0, boundary.index);
          buffer = buffer.slice(boundary.index + boundary[0].length);

          const event = this.parseEvent(block);
          if (event) {
            // The component appends text-chunk data to the visible answer.
            onEvent(event);
            if (event.name === 'error') {
              throw new Error(event.data.message || 'AI streaming could not finish.');
            }
            if (event.name === 'completed') {
              completed = true;
            }
          }
          boundary = /\r?\n\r?\n/.exec(buffer);
        }
      }
    } finally {
      // Release the reader even on cancellation, error, or disconnection.
      // If the loop ended early, stop consuming the response body.
      if (!completed) {
        try {
          await reader.cancel();
        } catch {
          // Ignore cancellations when the transport is already disconnected.
        }
      }
      reader.releaseLock();
    }

    // A disconnected request is NOT success. Only the completed event confirms
    // the service reached its successful database-save step.
    if (!completed) {
      throw new Error('Streaming stopped before the completed event. The response may not have been saved.');
    }
  }

  private async openStream(conversationId: string, message: string, signal: AbortSignal): Promise<Response> {
    const token = this.auth.accessToken();
    if (!token) {
      throw new Error('Please sign in to use AI conversations.');
    }

    return fetch(`${API_BASE_URL}/api/ai/conversations/${encodeURIComponent(conversationId)}/stream`, {
      method: 'POST',
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json',
        'Accept': 'text/event-stream'
      },
      body: JSON.stringify({ message }),
      cache: 'no-store',
      signal
    });
  }

  private async refreshOrThrow(): Promise<void> {
    // Reuse the EXISTING refresh-token endpoint and save updated tokens.
    const ok = await firstValueFrom(this.auth.refresh());
    if (!ok) {
      throw new Error('Your session has expired. Please sign in again.');
    }
  }

  private parseEvent(block: string): AIStreamingEvent | null {
    let name = 'message';
    const dataLines: string[] = [];

    // An SSE event may contain multiple data: lines. Blank lines end events.
    for (const line of block.split(/\r?\n/)) {
      if (line.startsWith('event:')) {
        name = line.slice(6).trim();
      } else if (line.startsWith('data:')) {
        const value = line.slice(5);
        dataLines.push(value.startsWith(' ') ? value.slice(1) : value);
      }
    }

    const validNames: AIStreamingEventName[] = ['started', 'text-chunk', 'completed', 'error'];
    if (!validNames.includes(name as AIStreamingEventName)) {
      return null; // Ignore unknown future event types.
    }

    const dataText = dataLines.join('\n');
    let data: AIStreamingPayload = {};
    if (dataText) {
      try {
        data = JSON.parse(dataText) as AIStreamingPayload;
      } catch {
        throw new Error('The server sent invalid JSON in an SSE event.');
      }
    }

    return { name: name as AIStreamingEventName, data };
  }
}
