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
        companyInputs.forEach(function (field) { field.required = isCompany; });
        techInputs.forEach(function (field) { field.required = isTechnician; });
        centerInputs.forEach(function (field) { field.required = isServiceCenter; });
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