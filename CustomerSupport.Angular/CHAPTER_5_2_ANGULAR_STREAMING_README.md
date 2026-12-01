# Chapter 5.1 + 5.2 — AI Conversations in Angular 21

This is the complete updated **CustomerSupport.Angular** source project. The original application features (tickets, dashboards, knowledge base, account, authentication, and ticket AI assistant) are preserved.

## New screens

- **AI Conversations:** `/ai/conversations` (authenticated users)
  - Create a conversation with an optional title.
  - List/select all conversations belonging to the current authenticated user.
  - View the complete saved message history in `SequenceNumber` order.
  - **Send normally:** call the existing non-streaming endpoint, wait for a complete response, then reload stored history.
  - **Stream response:** call the separate SSE controller and display each `text-chunk` fragment progressively.
  - **Cancel stream:** terminate the browser request and reload saved history (partial text is never claimed to be saved).
  - Delete a conversation; reload after successful API `204 No Content`.
- **AI Memory:** `/ai/memory` (authenticated users)
  - List, create/update, and delete user memory preferences.
  - Control `allowInChat`; the backend decides which memories are eligible for AI context.

Both screens appear in the existing **Resources** navigation for signed-in users. The normal and streaming features work on the **same** SQL Server conversation and history records.

## Required Web API endpoints

Existing Chapter 5.1:

```text
POST   /api/ai/conversations
GET    /api/ai/conversations
GET    /api/ai/conversations/{conversationId}/messages
POST   /api/ai/conversations/{conversationId}/messages
DELETE /api/ai/conversations/{conversationId}
GET    /api/ai/memory
PUT    /api/ai/memory
DELETE /api/ai/memory/{memoryKey}
```

New Chapter 5.2 (in your **separate** `AIConversationStreamingController`):

```text
POST /api/ai/conversations/{conversationId}/stream
Authorization: Bearer <JWT>
Content-Type: application/json
Accept: text/event-stream
Body: { "message": "..." }
```

On success, the API sends `started`, zero or more `text-chunk`, and finally `completed`. On failure after streaming starts, it may send `error`. The `completed` event must follow successful database saving, as in Chapter 5.2. The application does not invent SSE events or save fragments itself.

**Important:** The provided Angular ZIP dated October 2026 had **no Chapter 5.1 AI Conversations pages**. This update adds both normal conversation management and streaming screens; it does not replace or change the original Ticket AI Assistance page.

## Getting started

1. Open the **CustomerSupport.Angular** folder in VS Code / Visual Studio 2026.
2. Check the single API setting `src/app/core/config/api.config.ts`. The **uploaded project** has `https://localhost:7172`; set it to your actual CustomerSupport.API HTTPS URL.
3. Start the .NET 10 CustomerSupport.API with Chapter 5.1 and Chapter 5.2 streaming controller.
4. In the Web API, allow `http://localhost:4200` using your existing CORS configuration. The `fetch` POST uses an Authorization header, so the browser sends a CORS preflight request. Permit POST and the `Authorization`, `Content-Type`, `Accept` headers as appropriate. For a different Angular dev URL, allow that origin instead.
5. Run `npm install` from the Angular folder. Dependencies are deliberately not bundled in this ZIP (the original ZIP contained Windows-only native modules).
6. Run `npm start`, then visit `http://localhost:4200`.
7. Sign in, choose **AI Conversations** from Resources, create a conversation, and try **Send normally** then **Stream response** on the same chat.
8. Visit **AI Memory** if you want to add preferences such as `preferred_language` and permit use in future AI conversations.

## How the browser streaming client works

Angular `HttpClient` handles the normal JSON API calls and continues using the existing `authInterceptor` for bearer tokens and 401 refresh. The new `AIConversationStreamingService` uses **fetch()** for the streaming POST, because it must read `ReadableStream` chunks during generation. It explicitly sends the access token, refreshes an expiring token before streaming, and retries **one time** after a pre-stream 401. The parser combines partial network chunks until each SSE blank-line event delimiter, then dispatches `started`, `text-chunk`, `completed`, and `error`.

On the conversation screen, the current question and streamed text appear with a **pending** label until saved. When `completed` is received, the component reloads actual saved history from the Web API. If the stream is cancelled or fails, the UI reloads history to avoid treating a partial answer as a database record. Cancel is cooperative: if database saving has already committed, a refresh may show the saved exchange.

Browser native `EventSource` is **not** used: it makes GET requests and cannot attach an arbitrary Bearer Authorization header, while our backend has a secured **POST** endpoint.

## Testing checklist

1. Log in; create `Payment pending` conversation.
2. Click **Send normally**, wait for the full answer, and check that messages #1 and #2 are shown.
3. Ask a follow-up and click **Stream response**. See the text grow in the AI message box as `text-chunk` events arrive.
4. Confirm that saved history has #1 through #4, and both message types were saved. Both methods reuse all prior history.
5. Navigate away/back; reload and check the same history.
6. Click **Cancel stream** midway through a longer response. Ensure the UI reloads the actual persisted conversation, not the partial text.
7. Delete the conversation and verify its disappearance from the list.
8. Save a user memory with `allowInChat=true`, revisit and edit it, then delete it.
9. Sign out. Verify routes require login. Ensure the Web API enforces the same authentication and ownership.

## File additions and changes

Added under `src/app/features/ai-conversations/`:

```text
models/ai-conversation.model.ts
services/ai-conversations.service.ts
services/ai-conversation-streaming.service.ts
pages/ai-conversations/ai-conversations.component.ts
pages/ai-conversations/ai-conversations.component.html
pages/ai-memory/ai-memory.component.ts
pages/ai-memory/ai-memory.component.html
```

Updated:

```text
src/app/app.routes.ts                          new lazy routes
src/app/app.component.ts                       AI navigation links
src/app/core/auth/services/auth.service.ts    access-token expiry helper
src/app/core/http/services/api-client.service.ts  handle 204-only DELETE endpoints
scripts/verify-structure.mjs                   reflect two added routes
README.md                                      instructions
```

No Angular Material, external SSE library, custom CSS, or new npm dependencies are required.

## Validation

- `npm run verify:structure` — PASSED: 33 routes, 20 component templates, 11 feature/core services.
- Angular compiler: `ngc -p tsconfig.app.json --noEmit` — PASSED, including Angular template type checking.
- Full `ng build` could **not be completed in the testing container** because the supplied `node_modules` archive contains Windows-only `@esbuild/win32-x64`. This ZIP excludes `node_modules`. Run `npm install` on your own machine to restore the correct native binaries before building.

## Troubleshooting

- `401 Unauthorized` — sign in again; ensure valid access/refresh tokens and the existing refresh endpoint.
- `404` on streaming — check that the separate Web API controller is registered with the `/api/ai/conversations/{conversationId}/stream` route.
- CORS failure — configure the Web API CORS allow-list to include your Angular dev origin; Angular cannot override server CORS.
- No updates until the end — check the selected AI adapter's actual streaming support, proxy buffering, and SSE content type.
- Stream ends without `completed` — generation, persistence, or network delivery may have failed; reload the saved message history to confirm.
- Non-streaming works, streaming fails — verify the direct `fetch()` endpoint, Authorization header, and that the Web API emits `text-chunk` events (not the old `delta` events).
- Long conversations — the Chapter 5.1/5.2 backend example uses a size guard, but does not silently summarize or trim history. Start a new conversation when that backend limit is reached.
