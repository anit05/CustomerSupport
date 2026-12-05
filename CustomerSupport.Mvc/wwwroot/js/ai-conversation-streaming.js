// Chapter 5.2: Read the SSE stream through MVC, not directly from the API.
// The JWT remains in the server-side MVC session; the browser sends its
// existing antiforgery token to the MVC streaming endpoint.
(() => {
    'use strict';

    const form = document.getElementById('aiChatForm');
    const input = document.getElementById('aiMessage');
    const history = document.getElementById('aiChatHistory');
    const normalButton = document.getElementById('aiChatSendButton');
    const streamButton = document.getElementById('aiChatStreamButton');
    const cancelButton = document.getElementById('aiChatCancelStreamButton');
    const status = document.getElementById('aiStreamStatus');

    if (!form || !input || !history || !normalButton ||
        !streamButton || !cancelButton || !status) return;

    let controller = null;

    function showStatus(message, error = false) {
        status.textContent = message;
        status.classList.toggle('text-danger', error);
        status.classList.toggle('text-secondary', !error);
    }

    function setStreaming(active) {
        // Also stops Ctrl+Enter from submitting the normal form.
        form.dataset.streaming = String(active);
        streamButton.disabled = active;
        normalButton.disabled = active;
        input.readOnly = active;
        cancelButton.classList.toggle('d-none', !active);
    }

    function appendMessage(role, text, fromUser) {
        // Use textContent, not innerHTML: AI output is untrusted text.
        const article = document.createElement('article');
        article.className = 'ai-message ' +
            (fromUser ? 'user-message' : 'assistant-message');

        const avatar = document.createElement('span');
        avatar.className = 'ai-message-avatar';
        avatar.setAttribute('aria-hidden', 'true');
        const icon = document.createElement('i');
        icon.className = 'bi ' + (fromUser ? 'bi-person' : 'bi-stars');
        avatar.appendChild(icon);

        const body = document.createElement('div');
        body.className = 'ai-message-body';
        const heading = document.createElement('div');
        heading.className = 'ai-message-heading';
        const title = document.createElement('strong');
        title.textContent = role;
        heading.appendChild(title);
        const content = document.createElement('div');
        content.className = 'ai-message-content';
        content.textContent = text;

        body.append(heading, content);
        article.append(avatar, body);
        history.appendChild(article);
        history.scrollTop = history.scrollHeight;
        return { article, content };
    }

    function onSseEvent(eventBlock, assistant, onCompleted) {
        // Each SSE event contains event: and data: lines separated
        // from the next event by one blank line.
        let name = 'message';
        const dataLines = [];
        for (const line of eventBlock.split('\n')) {
            if (line.startsWith('event:')) name = line.slice(6).trim();
            if (line.startsWith('data:')) dataLines.push(line.slice(5).trimStart());
        }
        if (dataLines.length === 0) return;

        const data = JSON.parse(dataLines.join('\n'));
        if (name === 'started') {
            showStatus('Generating AI response...');
        } else if (name === 'text-chunk') {
            // Append each fragment without adding spaces or line breaks.
            // The AI provider determines the text-chunk boundaries.
            assistant.textContent += data.text || '';
            history.scrollTop = history.scrollHeight;
        } else if (name === 'completed') {
            // The Web API sends this AFTER saving the complete exchange.
            onCompleted();
            showStatus('Response completed and saved. Refresh to verify history.');
        } else if (name === 'error') {
            // Do not treat partial displayed text as a saved conversation.
            throw new Error(data.message || 'Streaming failed.');
        }
    }

    cancelButton.addEventListener('click', () => {
        if (controller) controller.abort();
    });

    streamButton.addEventListener('click', async () => {
        const message = input.value.trim();
        if (message.length < 2 || message.length > 4000) {
            showStatus('Enter a message containing 2 to 4,000 characters.', true);
            input.focus();
            return;
        }

        const token = form.querySelector('input[name="__RequestVerificationToken"]')?.value;
        if (!token) {
            showStatus('The security token is missing. Refresh the page and retry.', true);
            return;
        }

        controller = new AbortController();
        setStreaming(true);
        showStatus('Connecting to the streaming API...');

        // Show the question and a temporary AI reply while streaming.
        const welcome = history.querySelector('.ai-chat-welcome');
        if (welcome) welcome.hidden = true;
        const userPreview = appendMessage('You', message, true);
        const assistantPreview = appendMessage('AI assistant', '', false);
        let completed = false;

        try {
            const response = await fetch(form.dataset.streamUrl, {
                method: 'POST',
                credentials: 'same-origin',
                headers: {
                    'Content-Type': 'application/json',
                    'Accept': 'text/event-stream',
                    'RequestVerificationToken': token
                },
                body: JSON.stringify({ message }),
                signal: controller.signal
            });

            // The MVC authentication filter may redirect to Login if the
            // backend token could not be refreshed.
            if (response.redirected && new URL(response.url).pathname === '/login') {
                window.location.assign(response.url);
                return;
            }

            if (!response.ok) {
                let explanation = 'Streaming request failed (HTTP ' + response.status + ').';
                try {
                    const detail = await response.json();
                    if (detail.message) explanation = detail.message;
                } catch { /* The response may be non-JSON. */ }
                throw new Error(explanation);
            }

            if (!response.headers.get('content-type')?.includes('text/event-stream') || !response.body) {
                throw new Error('The server did not return an SSE response.');
            }

            const reader = response.body.getReader();
            const decoder = new TextDecoder();
            let pending = '';

            // Read chunks without waiting for the full HTTP response.
            while (true) {
                const { value, done } = await reader.read();
                if (done) break;

                pending += decoder.decode(value, { stream: true });
                // Normalize CRLF; partial line endings remain in pending.
                pending = pending.replace(/\r\n/g, '\n');

                // Process only complete SSE events (terminated by a blank line).
                let separator;
                while ((separator = pending.indexOf('\n\n')) !== -1) {
                    const eventBlock = pending.slice(0, separator);
                    pending = pending.slice(separator + 2);
                    onSseEvent(eventBlock, assistantPreview.content, () => {
                        completed = true;
                    });
                }
            }

            if (!completed) {
                throw new Error('The stream closed without a completed event. Refresh to verify history.');
            }

            input.value = '';
        } catch (error) {
            if (error.name === 'AbortError') {
                showStatus('Streaming cancelled. Refresh to verify whether anything was saved.', true);
            } else {
                showStatus(error.message || 'Streaming failed.', true);
            }

            // The Web API saves messages only on successful completion.
            // On failure, remove temporary display messages to avoid
            // presenting unsaved fragments as conversation history.
            userPreview.article.remove();
            assistantPreview.article.remove();
            if (welcome) welcome.hidden = false;
        } finally {
            controller = null;
            setStreaming(false);
        }
    });
})();
