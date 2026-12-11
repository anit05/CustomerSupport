(() => {
    'use strict';
    const host = document.getElementById('jobPanelHost');
    const pause = document.getElementById('jobPause');
    const message = document.getElementById('jobRefreshMessage');
    const refresh = document.getElementById('jobRefreshNow');
    let timer, controller, paused = false, submitting = false, busy = false, failures = 0;
    const active = () => host?.querySelector('[data-job-panel]')?.dataset.active === 'true';
    const say = text => { if (message) message.textContent = text; };
    function clearTimer() { window.clearTimeout(timer); }
    function schedule() {
        clearTimer();
        if (active() && !paused && !submitting && !document.hidden) {
            timer = window.setTimeout(poll, Math.min(30000, 5000 * Math.pow(2, failures)));
        }
    }
    async function poll() {
        if (!host || busy || submitting) return;
        clearTimer();
        busy = true;
        controller = new AbortController();
        try {
            const response = await fetch(host.dataset.panelUrl, {
                credentials: 'same-origin', cache: 'no-store', signal: controller.signal
            });
            // Existing MVC authentication filter redirects an expired session to login.
            if (response.redirected) {
                const target = new URL(response.url, window.location.origin);
                // Return to the full details page, not the partial polling endpoint.
                if (target.origin === window.location.origin && target.pathname === '/login') {
                    target.searchParams.set('returnUrl', window.location.pathname + window.location.search);
                }
                paused = true;
                window.location.assign(target.href);
                return;
            }
            if (response.status === 401 || response.status === 403 || response.status === 404) {
                paused = true;
                say('Live updates stopped. Refresh to check access to this job.');
                return;
            }
            if (!response.ok) throw new Error('Unable to refresh job status');
            const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
            const panel = doc.querySelector('[data-job-panel]');
            if (!panel) throw new Error('Unexpected status response');
            // Avoid replacing a cancel form that is being submitted or currently focused.
            if (submitting || host.contains(document.activeElement)) {
                say('Live updates will resume after you leave the current control.');
                return;
            }
            // HTML originates from our encoded Razor partial, not raw AI-generated HTML.
            host.replaceChildren(document.importNode(panel, true));
            failures = 0;
            say(active() ? 'Live status · Updated ' + new Date().toLocaleTimeString() : 'Final job status. Live updates stopped.');
            if (pause) pause.hidden = !active();
        } catch (error) {
            if (error.name !== 'AbortError') {
                failures = Math.min(failures + 1, 3);
                say('Could not refresh. Last known status is shown; retrying with a short delay.');
            }
        } finally {
            busy = false;
            schedule();
        }
    }
    if (host && active()) {
        pause.hidden = false;
        pause.addEventListener('click', () => {
            paused = !paused;
            pause.textContent = paused ? 'Resume live updates' : 'Pause live updates';
            if (paused) { clearTimer(); controller?.abort(); say('Live updates paused. The server continues processing.'); }
            else { say('Resuming live updates…'); poll(); }
        });
        refresh.addEventListener('click', event => {
            if (!paused && !submitting) { event.preventDefault(); poll(); }
        });
        document.addEventListener('visibilitychange', () => {
            if (document.hidden) { clearTimer(); controller?.abort(); }
            else if (!paused && active() && !submitting) poll();
        });
        window.addEventListener('pagehide', () => { clearTimer(); controller?.abort(); });
        schedule();
    }
    document.addEventListener('submit', event => {
        const form = event.target.closest('[data-job-form]');
        if (!form) return;
        if (submitting) { event.preventDefault(); return; }
        if (form.dataset.confirmCancel && !window.confirm('Cancel this report job? A running AI request may not stop immediately.')) {
            event.preventDefault(); return;
        }
        submitting = true;
        clearTimer(); controller?.abort();
        form.querySelectorAll('button[type="submit"]').forEach(button => button.disabled = true);
        const notice = form.querySelector('[data-job-submitting]');
        if (notice) notice.hidden = false;
    });
    document.addEventListener('click', async event => {
        const button = event.target.closest('[data-copy-report]');
        if (!button) return;
        const report = document.getElementById('generatedReport');
        if (!report) return;
        try {
            await navigator.clipboard.writeText(report.innerText);
            button.textContent = 'Copied';
        } catch {
            say('Could not copy automatically. Select the report text and copy it manually.');
        }
    });
    // Restore controls if the browser returns a cached page via Back.
    window.addEventListener('pageshow', event => {
        if (!event.persisted) return;
        submitting = false;
        document.querySelectorAll('[data-job-form] button[type="submit"]').forEach(button => button.disabled = false);
        document.querySelectorAll('[data-job-submitting]').forEach(notice => notice.hidden = true);
        if (active() && !paused) schedule();
    });
})();
