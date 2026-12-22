// Front-end prototype transitions only. Real authentication will be handled by ASP.NET Core.
(function () {
    const loginView = document.querySelector('.login-view');
    const signupView = document.querySelector('.signup-view');
    const params = new URLSearchParams(window.location.search);
    const returnUrl = params.get('returnUrl');
    const serviceKey = params.get('serviceKey');

    const serviceDestinations = {
        'device-management': { individual: '/my-devices', company: '/company-equipment' },
        'ai-troubleshooting': { individual: '/ai-assistant', company: '/ai-assistant' },
        'technician-services': { individual: '/live-dispatch', company: '/company-requests' },
        'maintenance-tracking': { individual: '/services-history', company: '/company-maintenance' },
        'warranty-reminders': { individual: '/management/warranty', company: '/company-warranty' },
        'repair-vs-replace': { individual: '/management/repair-replace', company: '/company-reports' },
        'maintenance-history': { individual: '/management/maintenance-history', company: '/company-maintenance' },
        'company-management': { individual: '/company-dashboard', company: '/company-dashboard' }
    };

    const showSignup = document.getElementById('showSignup');
    const showLogin = document.getElementById('showLogin');
    function setView(name) {
        const toSignup = name === 'signup';
        if (!loginView || !signupView) return;
        const from = toSignup ? loginView : signupView;
        const to = toSignup ? signupView : loginView;
        if (to.classList.contains('active-view')) return;
        from.classList.remove('active-view'); from.classList.add('exit-left');
        to.classList.add('active-view'); to.classList.remove('exit-left');
        [[showLogin, !toSignup], [showSignup, toSignup]].forEach(function (pair) {
            if (!pair[0]) return;
            pair[0].classList.toggle('is-active', pair[1]);
            pair[0].setAttribute('aria-selected', pair[1] ? 'true' : 'false');
        });
    }
    if (showSignup) showSignup.addEventListener('click', function () { setView('signup'); });
    if (showLogin) showLogin.addEventListener('click', function () { setView('login'); });
    if (params.get('signup') === 'true' || window.homemindInitialSignup) setView('signup');

    const roleNames = { individual: 'Individual', technician: 'Technician', company: 'Company', 'service-center': 'Agent', admin: 'Admin' };
    const accountType = document.getElementById('accountType');
    const technicianFields = document.getElementById('technicianFields');
    const serviceCenterFields = document.getElementById('serviceCenterFields');
    const techInputs = technicianFields ? technicianFields.querySelectorAll('input[name=serviceArea], input[name=yearsOfExperience]') : [];
    const centerInputs = serviceCenterFields ? serviceCenterFields.querySelectorAll('input') : [];
    const companyFields = document.getElementById('companyFields');
    const companyInputs = companyFields ? companyFields.querySelectorAll('input') : [];
    const loginRoleName = document.getElementById('loginRoleName');
    const signupRoleName = document.getElementById('signupRoleName');

    function selectedRole(picker) {
        const checked = picker && picker.querySelector('input:checked');
        return checked ? checked.value : 'individual';
    }

    function updateSignupFields() {
        const type = accountType ? accountType.value : 'individual';
        const isTechnician = type === 'technician';
        const isServiceCenter = type === 'service-center';
        if (technicianFields) technicianFields.hidden = !isTechnician;
        if (serviceCenterFields) serviceCenterFields.hidden = !isServiceCenter;
        const isCompany = type === 'company';
        if (companyFields) companyFields.hidden = !isCompany;
        companyInputs.forEach(function (field) { field.required = isCompany; field.disabled = !isCompany; });
        techInputs.forEach(function (field) { field.required = isTechnician; });
        centerInputs.forEach(function (field) { field.required = isServiceCenter; field.disabled = !isServiceCenter; });
        document.querySelectorAll('.brand-verification-row').forEach(function (row) {
            const choice = row.querySelector('input[type=checkbox]');
            const wrapper = row.querySelector('[data-brand-file]');
            const file = wrapper.querySelector('input') || document.querySelector('input[name=brandDocument_' + choice.value + ']');
            choice.required = false;
            wrapper.hidden = !isServiceCenter || !choice.checked;
            file.disabled = wrapper.hidden;
            file.required = !wrapper.hidden;
        });
        if (signupRoleName) signupRoleName.textContent = roleNames[type] || 'Individual';
    }

    const loginPicker = document.querySelector('[data-picker="login"]');
    const signupPicker = document.querySelector('[data-picker="signup"]');

    function setPicker(picker, value) {
        const input = picker && picker.querySelector('input[value="' + value + '"]');
        if (input) input.checked = true;
    }

    // the chosen account type stays the same between Sign in and Create account
    if (loginPicker) loginPicker.addEventListener('change', function () {
        const role = selectedRole(loginPicker);
        if (loginRoleName) loginRoleName.textContent = roleNames[role];
        if (role !== 'admin' && accountType) {
            setPicker(signupPicker, role);
            accountType.value = role;
            updateSignupFields();
        }
    });
    if (signupPicker) signupPicker.addEventListener('change', function () {
        const role = selectedRole(signupPicker);
        setPicker(loginPicker, role);
        if (loginRoleName) loginRoleName.textContent = roleNames[role];
        if (accountType) {
            accountType.value = role;
            accountType.dispatchEvent(new Event('change'));
        }
        updateSignupFields();
    });

    // keep the role the user chose (after a failed sign in / sign up), or take it from ?type=
    const typeFromLink =
        window.homemindInitialSignup
            ? window.homemindAccountType
            : (window.homemindLoginRole || params.get('type'));
    if (roleNames[typeFromLink]) {
        setPicker(loginPicker, typeFromLink);
        if (typeFromLink !== 'admin') {
            setPicker(signupPicker, typeFromLink);
            if (accountType) accountType.value = typeFromLink;
        }
        if (loginRoleName) loginRoleName.textContent = roleNames[typeFromLink];
    }
    updateSignupFields();
    document.querySelectorAll(".brand-verification-row input[type=checkbox]").forEach(function (field) { field.addEventListener("change", updateSignupFields); });

    // the animated panel on the left can also choose the role
    document.addEventListener('homemind:role', function (event) {
        const key = event.detail;
        setPicker(loginPicker, key);
        if (loginRoleName) loginRoleName.textContent = roleNames[key];
        if (key !== 'admin' && accountType) {
            setPicker(signupPicker, key);
            accountType.value = key;
            updateSignupFields();
        }
    });

    // Forms submit normally to ASP.NET Core Identity. No demo authentication.
})();
// Business registration: one form, three steps. Never disable fields just because a step is hidden.
(function () {
    const form = document.querySelector('.signup-view .auth-form');
    if (!form) return;
    const type = document.getElementById('accountType');
    const account = document.getElementById('businessAccount');
    const company = document.getElementById('companyFields');
    const agent = document.getElementById('serviceCenterFields');
    const docs = document.getElementById('businessDocuments');
    const steps = document.getElementById('businessSteps');
    const nav = document.getElementById('businessNavigation');
    const next = document.getElementById('businessNext');
    const back = document.getElementById('businessBack');
    const final = [form.querySelector('.signup-commercial-note'), form.querySelector('.terms-container'), form.querySelector('button[type=submit]')];
    const ar = document.documentElement.lang.startsWith('ar');
    const tr = (en, arabic) => ar ? arabic : en;
    let step = 0, lastRole = '';
    const groups = [company, agent].map(panel => {
        const fields = Array.from(panel.querySelectorAll('.form-group')).filter(g => g.querySelector('input[type=file]') && !g.querySelector('input[type=checkbox]'));
        const box = document.createElement('div');
        box.className = 'business-document-list';
        docs.append(box);
        fields.forEach(g => box.append(g));
        return {panel, box, fields};
    });
    const brandRows = Array.from(agent.querySelectorAll('.brand-verification-row'));
    const brandDocs = document.createElement('div');
    brandDocs.className = 'business-document-list';
    docs.append(brandDocs);
    // Keep original brand-file wrappers in their rows for the existing change handler.
    const brandFiles = brandRows.map(row => {
        const source = row.querySelector('[data-brand-file]');
        const slot = document.createElement('div');
        slot.className = 'business-brand-document';
        brandDocs.append(slot);
        return {row, source, slot};
    });
    function render() {
        const role = type.value;
        const business = role === 'company' || role === 'service-center';
        const lastStep = role === 'company' ? 1 : 2;
        if (role !== lastRole) { step = 0; lastRole = role; }
        form.classList.toggle('business-wizard', business);
        steps.hidden = nav.hidden = !business;
        account.hidden = business && step !== 0;
        company.hidden = role !== 'company' || step !== 1;
        agent.hidden = role !== 'service-center' || step !== 1;
        docs.hidden = !business || step !== 2;
        groups.forEach(g => {
            const active = business && g.panel === (role === 'company' ? company : agent);
            g.box.hidden = !active;
            g.fields.forEach(field => field.querySelectorAll('input').forEach(input => { input.disabled = !active; input.required = active; }));
        });
        // Move the actual file input, not a clone, so selections survive Back/Continue.
        brandFiles.forEach(({row, source, slot}) => {
            const choice = row.querySelector('input[type=checkbox]');
            const file = source.querySelector('input') || slot.querySelector('input');
            const active = role === 'service-center' && choice.checked;
            slot.hidden = !active;
            file.disabled = !active; file.required = active;
            if (active && step === 2) {
                if (!slot.contains(file)) { slot.textContent = choice.parentElement.textContent.trim() + ' — ' + tr('Authorization certificate','شهادة الاعتماد'); slot.append(file); }
            } else if (!source.contains(file)) source.append(file);
            source.hidden = true;
        });
        brandDocs.hidden = role !== 'service-center';
        final.forEach(el => el.hidden = business && step !== lastStep);
        back.hidden = step === 0;
        next.hidden = step === lastStep;
        steps.querySelectorAll('span').forEach((el,i) => { el.hidden = i > lastStep; el.classList.toggle('current',i===step); el.classList.toggle('complete',i<step); });
    }
    // Existing role handler expects each brand file to be inside its row.
    function restoreBrandFiles() { brandFiles.forEach(({source,slot}) => { const file=slot.querySelector('input'); if(file) source.append(file); }); }
    document.addEventListener('change', restoreBrandFiles, true);
    document.addEventListener('homemind:role', restoreBrandFiles, true);
    document.addEventListener('change', render);
    document.addEventListener('homemind:role', render);
    function validate(panel) {
        for (const input of panel.querySelectorAll('input,select,textarea')) {
            if (input.type !== 'file' && !input.disabled && !input.checkValidity()) { input.reportValidity(); return false; }
        }
        return true;
    }
    next.addEventListener('click', () => {
        if (step === 0 && !validate(account)) return;
        if (step === 1) {
            if (type.value === 'service-center' && !brandRows.some(row => row.querySelector('input[type=checkbox]').checked)) { alert(tr('Select at least one authorized brand.','اختر علامة تجارية معتمدة واحدة على الأقل.')); return; }
            if (!validate(type.value === 'company' ? company : agent)) return;
        }
        step++; render(); steps.scrollIntoView({block:'nearest'});
    });
    back.addEventListener('click', () => { step--; render(); });
    form.addEventListener('invalid', e => {
        if (!form.classList.contains('business-wizard')) return;
        if (account.contains(e.target)) step = 0;
        else if (docs.contains(e.target)) step = 2;
        else step = 1;
        render();
    }, true);
    if(ar) { steps.children[0].textContent='1 · الحساب'; steps.children[1].textContent='2 · المنشأة'; steps.children[2].textContent='3 · الوثائق'; }
    render();
})();
