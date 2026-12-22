(function () {
    if (/ai-assistant$/i.test(location.pathname) || document.querySelector('.hm-ai-float')) return;

    const providerRole = document.body.dataset.providerRole || '';
    const companyAuth = document.body.dataset.companyAuth === 'true';
    const inferredRole = inferRoleFromPath();
    const aiTarget = (document.body.dataset.individualAuth === 'true' || (!providerRole && !companyAuth && !inferredRole)) ? '/mindo' : companyAuth ? '/company-ai-assistant' : providerRole === 'admin' || inferredRole === 'admin' ? '/provider-ai-assistant' : providerRole ? '/provider-ai-assistant' : '/ai-assistant';
    const loginTarget = '/login';
    const individualAuth = document.body.dataset.individualAuth === 'true';
    const authenticated = individualAuth || !!providerRole || companyAuth;
    const role = companyAuth ? 'company' : providerRole || (individualAuth ? 'individual' : (inferredRole || 'individual'));
    const context = role === 'technician' ? 'technician'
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
    button.setAttribute('aria-label', 'Open HOMEmind AI chat');
    button.setAttribute('aria-expanded', 'false');
    button.innerHTML = '<span class="hm-ai-float__label">Talk to HOMEmind AI</span><span class="hm-ai-float__orb" aria-hidden="true"><span class="hm-ai-bot"><span class="hm-ai-bot__ear left"></span><span class="hm-ai-bot__ear right"></span><span class="hm-ai-bot__face"><i></i><i></i></span><span class="hm-ai-bot__mouth"></span></span></span>';
    document.body.appendChild(button);

    const backdrop = document.createElement('button');
    backdrop.type = 'button';
    backdrop.className = 'hm-ai-backdrop';
    backdrop.setAttribute('aria-label', 'Close AI chat');
    backdrop.tabIndex = -1;

    const panel = document.createElement('aside');
    panel.className = 'hm-ai-panel' + (individualAuth ? ' hm-mindo-panel' : (providerRole || companyAuth) ? ' hm-provider-panel' : '');
    panel.setAttribute('aria-label', 'HOMEmind AI assistant');
    panel.setAttribute('aria-hidden', 'true');
    panel.innerHTML = '<div class="hm-ai-panel__header"><div class="hm-ai-panel__identity"><span class="hm-ai-panel__avatar" aria-hidden="true"><span class="hm-ai-bot"><span class="hm-ai-bot__ear left"></span><span class="hm-ai-bot__ear right"></span><span class="hm-ai-bot__face"><i></i><i></i></span><span class="hm-ai-bot__mouth"></span></span></span><span><strong>' + (individualAuth ? 'Mindo' : (providerRole || companyAuth) ? (document.documentElement.lang.startsWith('ar') ? 'مساعد العمل' : 'Work assistant') : 'HOMEmind AI') + '</strong><small>' + contextLabel(context) + '</small></span></div><button class="hm-ai-panel__close" type="button" aria-label="Close chat"><i class="bi bi-x-lg"></i></button></div><iframe class="hm-ai-panel__frame" title="HOMEmind AI conversation" loading="lazy"></iframe>';
    document.body.append(backdrop, panel);
    if (individualAuth) { const style = document.createElement('style'); style.textContent = '.hm-mindo-panel{top:auto;bottom:16px;right:16px;height:min(680px,calc(100dvh - 32px));width:min(420px,calc(100vw - 32px));border-radius:20px;overflow:hidden;background:var(--c-white)} .hm-mindo-panel .hm-ai-panel__header{background:#123B5D;border:0} .hm-mindo-panel .hm-ai-panel__identity strong,.hm-mindo-panel .hm-ai-panel__identity small{color:#fff} .hm-mindo-panel .hm-ai-panel__frame{flex:1;min-height:0}'; document.head.append(style); }

    const frame = panel.querySelector('iframe');
    const closeButton = panel.querySelector('.hm-ai-panel__close');
    let frameLoaded = false;
    let lastFocus = null;

    function contextLabel(value) {
        return value === 'technician' ? 'Technician workspace'
            : value === 'service-center' ? 'Service center workspace'
                : value === 'company' ? 'Company workspace'
                    : value === 'admin' ? 'Admin workspace' : 'Your personal assistant';
    }

    function openPanel() {
        if (!authenticated) {
            const returnUrl = location.pathname + location.search + location.hash;
            window.location.href = loginTarget + '?returnUrl=' + encodeURIComponent(returnUrl);
            return;
        }
        lastFocus = document.activeElement;
        if (!frameLoaded) {
            frame.src = (providerRole || companyAuth) ? '/provider-ai-assistant?mode=work' : aiTarget === '/mindo' ? '/mindo?chat=1' : aiTarget + '?embedded=1&context=' + encodeURIComponent(context);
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
    closeButton.addEventListener('click', closePanel);
    backdrop.addEventListener('click', closePanel);
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && panel.classList.contains('is-open')) closePanel();
    });
})();
