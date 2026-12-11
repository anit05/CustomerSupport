// Small UI helpers only. All authorization, expiration and execution checks are on the API.
(() => {
    const form = document.getElementById('aiTicketActionForm');
    const message = document.getElementById('Message');
    document.getElementById('useTicketExample')?.addEventListener('click', () => {
        if (!message) return;
        message.value = document.getElementById('ticketActionExample').textContent.trim();
        message.focus();
    });

    let submitting = false;
    form?.addEventListener('submit', event => {
        if (submitting) {
            event.preventDefault();
            return;
        }
        submitting = true;
        document.getElementById('processTicketAction').disabled = true;
        document.getElementById('ticketActionProgress').hidden = false;
    });

    const actions = document.getElementById('ticketDecisionActions');
    if (!actions) return;

    const buttons = actions.querySelectorAll('button');
    const progress = document.getElementById('ticketDecisionProgress');
    const expires = Date.parse(actions.dataset.expires);
    let deciding = false;

    function checkExpiry() {
        if (deciding || !Number.isFinite(expires) || Date.now() < expires) return;
        buttons.forEach(button => button.disabled = true);
        progress.textContent = 'This proposal has expired. Refresh the page or prepare a new proposal.';
        progress.hidden = false;
        const status = document.getElementById('selectedApprovalStatus');
        status.textContent = 'Expired';
        status.classList.remove('text-bg-warning');
        status.classList.add('text-bg-secondary');
    }

    actions.querySelectorAll('form').forEach(decisionForm => {
        decisionForm.addEventListener('submit', event => {
            if (deciding || (Number.isFinite(expires) && Date.now() >= expires)) {
                event.preventDefault();
                checkExpiry();
                return;
            }
            deciding = true;
            buttons.forEach(button => button.disabled = true);
            progress.textContent = 'Processing your decision. Please do not submit again.';
            progress.hidden = false;
        });
    });

    checkExpiry();
    window.setInterval(checkExpiry, 1000);
})();
