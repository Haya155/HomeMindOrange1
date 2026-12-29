(function () {
    if (window.self !== window.top || /\/(?:provider-ai-assistant|(?:company-)?ai-assistant\/diagnosis)\/?$/i.test(location.pathname) || document.querySelector('.hm-ai-float')) return;

    const providerRole = document.body.dataset.providerRole || '';
    const companyAuth = document.body.dataset.companyAuth === 'true';
    const inferredRole = inferRoleFromPath();
    const individualAuth = document.body.dataset.individualAuth === 'true' && !companyAuth && !providerRole;
    const aiTarget = individualAuth ? '/mindo' : '/provider-ai-assistant?mode=work';
    const ar = document.documentElement.lang.startsWith('ar');
    const t = (en, arabic) => ar ? arabic : en;
    const authenticated = individualAuth || !!providerRole || companyAuth;
    const role = companyAuth ? 'company' : providerRole || (individualAuth ? 'individual' : (inferredRole || 'individual'));
    const context = !authenticated ? 'visitor' : role === 'technician' ? 'technician'
        : role === 'service-center' ? 'service-center'
            : role === 'company' ? 'company'
                : role === 'admin' ? 'admin' : 'individual';

    function inferRoleFromPath() {
        const path = location.pathname.toLowerCase();
        if (path.includes('technician')) return 'technician';
        if (path.includes('service-center')) return 'service-center';
        if (path.includes('company')) return 'company';
        if (path.includes('admin')) return 'admin';
        return null;
    }

    const button = document.createElement('button');
    button.type = 'button';
    button.className = 'hm-ai-float';
    button.setAttribute('aria-label', t('Open HOMEmind AI chat', 'فتح محادثة HOMEmind'));
    button.setAttribute('aria-expanded', 'false');
    button.innerHTML = '<span class="hm-ai-float__label">' + t('Talk to HOMEmind AI', 'تحدث مع HOMEmind') + '</span><span class="hm-ai-float__orb" aria-hidden="true"><span class="hm-ai-bot"><span class="hm-ai-bot__ear left"></span><span class="hm-ai-bot__ear right"></span><span class="hm-ai-bot__face"><i></i><i></i></span><span class="hm-ai-bot__mouth"></span></span></span>';
    document.body.appendChild(button);

    const backdrop = document.createElement('button');
    backdrop.type = 'button';
    backdrop.className = 'hm-ai-backdrop';
    backdrop.setAttribute('aria-label', t('Close AI chat', 'إغلاق المحادثة'));
    backdrop.tabIndex = -1;

    const panel = document.createElement('aside');
    panel.className = 'hm-ai-panel' + (individualAuth ? ' hm-mindo-panel' : (providerRole || companyAuth) ? ' hm-provider-panel' : '');
    panel.setAttribute('aria-label', 'HOMEmind AI assistant');
    panel.setAttribute('aria-hidden', 'true');
    panel.innerHTML = '<div class="hm-ai-panel__header"><div class="hm-ai-panel__identity"><span class="hm-ai-panel__avatar" aria-hidden="true"><span class="hm-ai-bot"><span class="hm-ai-bot__ear left"></span><span class="hm-ai-bot__ear right"></span><span class="hm-ai-bot__face"><i></i><i></i></span><span class="hm-ai-bot__mouth"></span></span></span><span><strong>' + (individualAuth ? 'Mindo' : (providerRole || companyAuth) ? (document.documentElement.lang.startsWith('ar') ? 'مساعد العمل' : 'Work assistant') : 'HOMEmind AI') + '</strong><small>' + contextLabel(context) + '</small></span></div><button class="hm-ai-panel__close" type="button" aria-label="Close chat"><i class="bi bi-x-lg"></i></button></div><iframe class="hm-ai-panel__frame" title="HOMEmind AI conversation" loading="lazy"></iframe>';
    document.body.append(backdrop, panel);


    const frame = panel.querySelector('iframe');
    const closeButton = panel.querySelector('.hm-ai-panel__close');
    closeButton.setAttribute('aria-label', t('Close chat', 'إغلاق المحادثة'));
    frame.title = t('HOMEmind AI conversation', 'محادثة HOMEmind');
    let frameLoaded = false;
    if(individualAuth) frame.addEventListener('load',()=>{
        try { frame.contentWindow.addEventListener('hm-ai-usage-changed',()=>window.dispatchEvent(new Event('hm-ai-usage-changed'))); } catch {}
    });
    let lastFocus = null;
    const customerChat = companyAuth; // Individual diagnosis is handled within the original Mindo frame.
    let diagnosisFrame = null, diagnosisLoaded = false, selectedMode = 'assistant';
    let assistantTab = null, diagnosisTab = null, businessTab = null, loadedDiagnosticMode = null;
    if (customerChat) {
        const tabs = document.createElement('div');
        tabs.className = 'hm-ai-panel__tabs';
        tabs.setAttribute('role','group');
        tabs.setAttribute('aria-label',t('Chat modes','أنواع المحادثة'));
        function modeButton(text, active) {
            const b = document.createElement('button');
            b.type = 'button'; b.textContent = text; b.setAttribute('aria-pressed',String(active));
            tabs.append(b); return b;
        }
        assistantTab = modeButton(individualAuth ? 'Mindo' : t('Work assistant','مساعد العمل'),true);
        businessTab = modeButton(t('Business analytics','تحليل الشركة'),false);
        diagnosisTab = modeButton(t('Device diagnosis','تشخيص الأجهزة'),false);
        businessTab.addEventListener('click',()=>activateMode('business'));
        frame.before(tabs);
        diagnosisFrame = document.createElement('iframe');
        diagnosisFrame.className = 'hm-ai-panel__frame hm-ai-diagnosis-frame';
        diagnosisFrame.title = t('Device diagnosis conversation','محادثة تشخيص الأجهزة');
        diagnosisFrame.hidden = true;
        panel.append(diagnosisFrame);
        assistantTab.addEventListener('click',()=>activateMode('assistant'));
        diagnosisTab.addEventListener('click',()=>activateMode('diagnosis'));
        // In-frame links remain functional both in the drawer and as standalone pages.
        frame.addEventListener('load',()=>{
            try {
                frame.contentWindow.addEventListener('hm-ai-usage-changed',()=>window.dispatchEvent(new Event('hm-ai-usage-changed')));
                frame.contentDocument.querySelectorAll('[data-hm-diagnosis]').forEach(link=>{
                    link.addEventListener('click',e=>{e.preventDefault();activateMode('diagnosis');});
                });
            } catch {}
        });
        diagnosisFrame.addEventListener('load',()=>{
            try {
                diagnosisFrame.contentWindow.addEventListener('hm-ai-usage-changed',()=>window.dispatchEvent(new Event('hm-ai-usage-changed')));
                diagnosisFrame.contentDocument.querySelectorAll('[data-hm-chat-back]').forEach(link=>{
                    link.addEventListener('click',e=>{e.preventDefault();activateMode('assistant');});
                });
            } catch {}
        });
    }

    function diagnosisUrl(mode) {
        const url = new URL(companyAuth ? '/company-ai-assistant/diagnosis' : '/ai-assistant/diagnosis',location.origin);
        const page = new URLSearchParams(location.search);
        const device = document.getElementById('chatDevice')?.value || page.get('deviceId') || location.pathname.match(/\/device-details\/(\d+)$/i)?.[1];
        if (device && /^\d+$/.test(device)) url.searchParams.set('deviceId',device);
        const branch = document.getElementById('companyAiScope')?.dataset.locationId || page.get('locationId');
        if (companyAuth && branch && /^\d+$/.test(branch)) url.searchParams.set('locationId',branch);
        if (mode === 'business') url.searchParams.set('feature','BusinessAI');
        return url.href;
    }

    function activateMode(mode) {
        if (!customerChat) return;
        selectedMode = mode;
        const diagnostic = mode !== 'assistant';
        assistantTab.setAttribute('aria-pressed',String(!diagnostic));
        diagnosisTab.setAttribute('aria-pressed',String(mode === 'diagnosis'));
        businessTab.setAttribute('aria-pressed',String(mode === 'business'));
        frame.hidden = diagnostic;
        diagnosisFrame.hidden = !diagnostic;
        if (diagnostic && (!diagnosisLoaded || loadedDiagnosticMode !== mode)) {
            diagnosisFrame.src = diagnosisUrl(mode);
            loadedDiagnosticMode = mode;
            diagnosisLoaded = true;
        }
        if (!diagnostic && !frameLoaded) {
            frame.src = aiTarget;
            frameLoaded = true;
        }
        // Refresh shared allowance when returning to an already-open tool.
        try {
            const active = diagnostic ? diagnosisFrame : frame;
            active.contentWindow.dispatchEvent(new active.contentWindow.Event('hm-ai-usage-changed'));
        } catch {}
    }

    function contextLabel(value) {
        return value === 'visitor' ? t('Platform guide','دليل المنصة') : value === 'technician' ? t('Technician workspace','مساحة الفني')
            : value === 'service-center' ? t('Service center workspace','مساحة الوكيل')
                : value === 'company' ? t('Company workspace','مساحة الشركة')
                    : value === 'admin' ? t('Admin workspace','مساحة الإدارة') : t('Your personal assistant','مساعدك الشخصي');
    }

    function openPanel() {
        lastFocus = document.activeElement;
        if (customerChat) activateMode(selectedMode);
        else if (!frameLoaded) {
            frame.src = aiTarget;
            frameLoaded = true;
        }
        backdrop.classList.add('is-open');
        panel.classList.add('is-open');
        panel.setAttribute('aria-hidden', 'false');
        button.setAttribute('aria-expanded', 'true');
        document.body.classList.add('hm-ai-panel-open');
        closeButton.focus();
    }

    function closePanel() {
        backdrop.classList.remove('is-open');
        panel.classList.remove('is-open');
        panel.setAttribute('aria-hidden', 'true');
        button.setAttribute('aria-expanded', 'false');
        document.body.classList.remove('hm-ai-panel-open');
        if (lastFocus && typeof lastFocus.focus === 'function') lastFocus.focus();
    }

    button.addEventListener('click', openPanel);
    if (companyAuth) document.querySelectorAll('[data-hm-business-chat]').forEach(link => link.addEventListener('click', e => { e.preventDefault(); selectedMode='business'; openPanel(); }));
    document.querySelectorAll('[data-hm-open-chat]').forEach(link => link.addEventListener('click', event => { event.preventDefault(); openPanel(); }));
    if (new URLSearchParams(location.search).get('chat') === '1' && /^\/(home)?$/i.test(location.pathname)) openPanel();
    closeButton.addEventListener('click', closePanel);
    backdrop.addEventListener('click', closePanel);
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && panel.classList.contains('is-open')) closePanel();
    });
})();
