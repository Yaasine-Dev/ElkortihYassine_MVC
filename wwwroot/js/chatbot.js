(() => {
    const widget = document.querySelector('#chatbot-widget');
    if (!widget) return;

    const panel = document.querySelector('#chatbot-panel');
    const openButton = document.querySelector('#chatbot-open');
    const closeButton = document.querySelector('#chatbot-close');
    const messages = document.querySelector('#chatbot-messages');
    const emptyMessage = document.querySelector('#chatbot-empty');
    const typingIndicator = document.querySelector('#chatbot-typing');
    const form = document.querySelector('#chatbot-form');
    const input = document.querySelector('#chatbot-input');
    const sendButton = document.querySelector('#chatbot-send');
    const clearButton = document.querySelector('#chatbot-clear');
    const status = document.querySelector('#chatbot-status');
    const token = form.querySelector('input[name="__RequestVerificationToken"]').value;
    let conversationId = null;
    let historyLoaded = false;
    let busy = false;

    const setStatus = (text) => {
        status.textContent = text;
    };

    const addMessage = (content, role) => {
        if (emptyMessage.isConnected) emptyMessage.remove();
        const item = document.createElement('p');
        item.className = role === 'user'
            ? 'ml-8 rounded-lg bg-indigo-50 p-3 text-sm text-slate-800 whitespace-pre-wrap break-words'
            : 'mr-6 rounded-lg bg-slate-100 p-3 text-sm text-slate-700 whitespace-pre-wrap break-words';
        item.textContent = content;
        messages.insertBefore(item, typingIndicator);
        messages.scrollTop = messages.scrollHeight;
    };

    const getErrorMessage = async (response, fallback) => {
        try {
            const result = await response.json();
            return result.message || fallback;
        } catch {
            return fallback;
        }
    };

    const setBusy = (value) => {
        busy = value;
        sendButton.disabled = value;
        clearButton.disabled = value;
        typingIndicator.classList.toggle('hidden', !value);
        if (value) messages.scrollTop = messages.scrollHeight;
    };

    const loadHistory = async () => {
        if (historyLoaded) return;
        historyLoaded = true;
        setStatus('Chargement de la conversation…');
        try {
            const query = conversationId ? `?conversationId=${encodeURIComponent(conversationId)}` : '';
            const response = await fetch(`/Chatbot/History${query}`, { headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error(await getErrorMessage(response, 'Impossible de charger l’historique.'));
            const result = await response.json();
            conversationId = result.conversationId || null;
            for (const message of result.messages || []) {
                if (message.role === 'user' || message.role === 'assistant') addMessage(message.content, message.role);
            }
            setStatus('');
        } catch (error) {
            setStatus(error.message || 'Impossible de charger l’historique.');
            historyLoaded = false;
        }
    };

    const openPanel = async () => {
        panel.classList.remove('hidden');
        panel.setAttribute('aria-hidden', 'false');
        widget.classList.add('chatbot-is-open');
        openButton.setAttribute('aria-expanded', 'true');
        await loadHistory();
        input.focus();
    };

    const closePanel = (returnFocus = true) => {
        panel.classList.add('hidden');
        panel.setAttribute('aria-hidden', 'true');
        widget.classList.remove('chatbot-is-open');
        openButton.setAttribute('aria-expanded', 'false');
        if (returnFocus) openButton.focus();
    };

    const sendMessage = async (message, lessonId = null, lessonAction = null) => {
        if (busy || !message.trim()) return;
        addMessage(message, 'user');
        input.value = '';
        setStatus('');
        setBusy(true);
        try {
            const response = await fetch('/Chatbot/Ask', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                body: JSON.stringify({ conversationId, message, lessonId, lessonAction })
            });
            if (!response.ok) throw new Error(await getErrorMessage(response, 'Impossible d’envoyer le message.'));
            const result = await response.json();
            conversationId = result.conversationId;
            addMessage(result.message, 'assistant');
            if (result.isFallback) setStatus('Le service est temporairement indisponible.');
        } catch (error) {
            addMessage(error.message || 'Impossible d’envoyer le message.', 'assistant');
        } finally {
            setBusy(false);
            input.focus();
        }
    };

    openButton.addEventListener('click', () => {
        if (openButton.getAttribute('aria-expanded') === 'true') closePanel(false);
        else void openPanel();
    });
    closeButton.addEventListener('click', () => closePanel());
    widget.addEventListener('keydown', (event) => {
        if (event.key === 'Escape' && openButton.getAttribute('aria-expanded') === 'true') closePanel();
    });

    form.addEventListener('submit', (event) => {
        event.preventDefault();
        const message = input.value.trim();
        if (message) void sendMessage(message);
    });

    clearButton.addEventListener('click', async () => {
        if (busy) return;
        setStatus('');
        if (conversationId) {
            clearButton.disabled = true;
            try {
                const response = await fetch('/Chatbot/Clear', {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token },
                    body: JSON.stringify({ conversationId })
                });
                if (!response.ok) throw new Error(await getErrorMessage(response, 'Impossible d’effacer la conversation.'));
            } catch (error) {
                setStatus(error.message || 'Impossible d’effacer la conversation.');
                clearButton.disabled = false;
                return;
            }
        }

        conversationId = null;
        historyLoaded = true;
        messages.replaceChildren();
        messages.append(emptyMessage, typingIndicator);
        emptyMessage.textContent = 'Bonjour ! Posez-moi une question sur la plateforme ou l’apprentissage.';
        setStatus('');
        clearButton.disabled = false;
    });

    document.addEventListener('click', (event) => {
        const button = event.target.closest('[data-chatbot-action]');
        if (!button) return;
        const lessonId = Number(button.dataset.lessonId);
        const action = button.dataset.chatbotAction;
        if (!Number.isInteger(lessonId) || !['explain', 'summarize'].includes(action)) return;
        void openPanel().then(() => {
            const message = action === 'summarize'
                ? 'Résume cette leçon en français et souligne les idées essentielles.'
                : 'Explique cette leçon en français de façon claire, étape par étape.';
            void sendMessage(message, lessonId, action);
        });
    });
})();
