(() => {
    'use strict';
    const form = document.getElementById('chatForm');
    const input = document.getElementById('chatInput');
    const messages = document.getElementById('chatMessages');
    const error = document.getElementById('chatError');
    const feature = document.getElementById('aiFeature');
    const photo = document.getElementById('aiImage');
    const photoPanel = document.getElementById('aiImagePanel');
    if (!form || !input || !messages || !error) return;
    const submit = form.querySelector('button[type="submit"]');
    const ar = document.documentElement.lang.startsWith('ar');
    const t = (en, arabic) => ar ? arabic : en;
    const work = document.body.dataset.workMode === 'true';
    let busy = false, speakNext = false;
    function bottom() { messages.scrollTop = messages.scrollHeight; }
    bottom();

    if (photo && photoPanel && feature) {
        feature.addEventListener('change', () => {
            photoPanel.hidden = feature.value !== 'ImageAnalysis';
            photo.disabled = photoPanel.hidden;
            photo.required = !photoPanel.hidden;
            if (photoPanel.hidden) photo.value = '';
        });
    }

    const voice = document.createElement('button');
    voice.type = 'button';
    voice.className = 'ai-voice-button';
    voice.setAttribute('aria-label', t('Speak your message', 'أملِ رسالتك'));
    voice.title = t('Speak your message', 'أملِ رسالتك');
    voice.innerHTML = '<i class="bi bi-mic-fill" aria-hidden="true"></i>';
    const Recognition = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (Recognition) {
        submit.before(voice);
        const recognition = new Recognition();
        recognition.lang = document.documentElement.lang || 'en-US';
        recognition.interimResults = false;
        recognition.continuous = false;
        recognition.onstart = () => voice.classList.add('is-listening');
        recognition.onend = () => voice.classList.remove('is-listening');
        recognition.onresult = event => {
            if (busy) return;
            speakNext = true;
            input.value = event.results[0][0].transcript;
            input.focus();
        };
        voice.addEventListener('click', () => {
            if (!busy) { try { recognition.start(); } catch (_) {} }
        });
    } else {
        form.classList.add('no-voice');
    }

    const tools = [...document.querySelectorAll('.chat-tool')];
    for (const tool of tools) tool.addEventListener('toggle', () => {
        if (tool.open) for (const other of tools) if (other !== tool) other.open = false;
    });

    function sendForm() {
        if (typeof form.requestSubmit === 'function') form.requestSubmit();
        else submit.click();
    }
    const shortcuts = [...document.querySelectorAll('[data-prompt]')];
    for (const button of shortcuts) button.addEventListener('click', () => {
        if (busy) return;
        if (feature && feature.value !== 'GeneralQuestions') {
            feature.value = 'GeneralQuestions';
            feature.dispatchEvent(new Event('change'));
        }
        input.value = button.dataset.prompt;
        button.closest('details')?.removeAttribute('open');
        sendForm();
    });
    input.addEventListener('keydown', event => {
        if (event.key === 'Enter' && !event.shiftKey && !event.isComposing) {
            event.preventDefault();
            if (!busy && input.value.trim()) sendForm();
        }
    });

    function setError(text) { error.textContent = text || ''; error.hidden = !text; }
    function outgoing(text) {
        const node = document.createElement('div');
        node.className = 'chat-message user';
        const avatar = document.createElement('div');
        avatar.className = 'chat-avatar';
        const icon = document.createElement('i');
        icon.className = 'bi bi-person-fill';
        icon.setAttribute('aria-hidden', 'true');
        avatar.append(icon);
        const bubble = document.createElement('div');
        bubble.className = 'chat-bubble';
        const name = document.createElement('strong');
        name.textContent = t('You', 'أنت');
        const paragraph = document.createElement('p');
        paragraph.dir = 'auto';
        paragraph.textContent = text;
        bubble.append(name, paragraph);
        node.append(avatar, bubble);
        return node;
    }
    function speakReply() {
        if (!speakNext || !('speechSynthesis' in window)) return;
        const replies = messages.querySelectorAll('.chat-message.assistant:not(.chat-pending) .chat-bubble');
        const latest = replies[replies.length - 1]?.textContent?.trim();
        if (latest) {
            const utterance = new SpeechSynthesisUtterance(latest);
            utterance.lang = /[\u0600-\u06ff]/.test(latest) ? 'ar-JO' : 'en-US';
            window.speechSynthesis.cancel();
            window.speechSynthesis.speak(utterance);
        }
    }

    form.addEventListener('submit', async event => {
        if (busy) { event.preventDefault(); return; }
        const question = input.value.trim();
        if (!question) { event.preventDefault(); input.focus(); return; }
        // Leave normal form posting available when the browser cannot support the enhancement.
        if (typeof fetch !== 'function' || typeof FormData !== 'function' || typeof DOMParser !== 'function') return;
        event.preventDefault();

        // Capture the original form, including anti-forgery token, conversation id and optional photo,
        // BEFORE clearing the visible field. The same existing MVC action still handles the POST.
        const payload = new FormData(form);
        payload.set('question', question);
        busy = true;
        input.value = '';
        input.readOnly = true;
        setError('');
        for (const tool of tools) tool.open = false;
        const pending = document.getElementById('chatWaiting');
        const optimistic = outgoing(question);
        if (pending) { messages.insertBefore(optimistic, pending); pending.hidden = false; }
        else messages.append(optimistic);
        bottom();

        const controls = [submit, voice, ...shortcuts, ...document.querySelectorAll('.clear-chat'), feature, photo].filter(Boolean);
        const states = controls.map(control => [control, control.disabled]);
        for (const control of controls) control.disabled = true;
        form.setAttribute('aria-busy', 'true');
        let confirmed = false, refreshed = false;
        const abort = typeof AbortController === 'function' ? new AbortController() : null;
        const timeout = abort ? setTimeout(() => abort.abort(), work ? 90000 : 330000) : null;
        try {
            const response = await fetch(form.action, {
                method: 'POST', body: payload, credentials: 'same-origin',
                cache: 'no-store', redirect: 'follow', ...(abort ? {signal: abort.signal} : {})
            });
            if (!response.ok) {
                if (response.status === 401 || response.status === 403)
                    throw new Error(t('Access expired or denied. Refresh the page and sign in if needed.', 'انتهت صلاحية الوصول أو رُفض الطلب. حدّث الصفحة وسجّل الدخول عند الحاجة.'));
                throw new Error(t('The server could not confirm your message. Refresh before trying again.', 'لم يؤكد الخادم إرسال الرسالة. حدّث الصفحة قبل إعادة المحاولة.'));
            }
            const parsed = new DOMParser().parseFromString(await response.text(), 'text/html');
            const nextMessages = parsed.getElementById('chatMessages');
            const nextId = parsed.querySelector('#chatForm input[name="id"]');
            const nextError = parsed.getElementById('chatError');
            const nextToken = parsed.querySelector('#chatForm input[name="__RequestVerificationToken"]');
            const finalUrl = new URL(response.url || location.href, location.href);
            const currentUrl = new URL(form.action, location.href);
            // Never render a login page, unrelated redirect, or unexpected response as a chat.
            const pathKey = path => path.replace(/\/+$/, '').toLowerCase();
            if (finalUrl.origin !== location.origin || pathKey(finalUrl.pathname) !== pathKey(currentUrl.pathname.replace(/\/ask\/?$/i, '')) ||
                !nextMessages || !nextId || !nextError || parsed.body.dataset.chatRole !== document.body.dataset.chatRole)
                throw new Error(t('The session could not be confirmed. Refresh the page before retrying.', 'تعذر تأكيد الجلسة. حدّث الصفحة قبل إعادة المحاولة.'));
            messages.replaceChildren(...Array.from(nextMessages.childNodes));
            form.querySelector('[name="id"]').value = nextId.value;
            if (nextToken) form.querySelector('[name="__RequestVerificationToken"]').value = nextToken.value;
            refreshed = true;
            const serverError = nextError.textContent.trim();
            setError(serverError);
            confirmed = !serverError;
            // Retain the canonical GET URL, so refresh never resends a message.
            try { history.replaceState(null, '', finalUrl.href); } catch (_) {}
            if (confirmed) {
                if (photo) photo.value = '';
                speakReply();
            } else input.value = question;
        } catch (ex) {
            if (!refreshed) optimistic.remove();
            input.value = question;
            setError(ex.name === 'AbortError'
                ? t('The answer took too long. Refresh to check whether the message was saved before retrying.', 'استغرقت الإجابة وقتاً طويلاً. حدّث الصفحة للتحقق من حفظ الرسالة قبل إعادة المحاولة.')
                : ex.name === 'TypeError' ? t('Network error. Refresh to check the conversation before retrying.', 'مشكلة في الاتصال. حدّث الصفحة للتحقق من المحادثة قبل إعادة المحاولة.')
                : ex.message || t('Unable to confirm the message. Refresh before retrying.', 'تعذر تأكيد الرسالة. حدّث الصفحة قبل إعادة المحاولة.'));
        } finally {
            if (timeout !== null) clearTimeout(timeout);
            const waiting = document.getElementById('chatWaiting');
            if (waiting) waiting.hidden = true;
            for (const [control, wasDisabled] of states) control.disabled = wasDisabled;
            form.removeAttribute('aria-busy');
            input.readOnly = false;
            busy = false;
            speakNext = false;
            bottom();
            // Do not force mobile keyboard to reopen after a reply.
            window.dispatchEvent(new Event('hm-ai-usage-changed'));
        }
    });
})();
