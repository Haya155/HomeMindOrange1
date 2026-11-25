// Sign in / register / reset: switches the animated scene for each audience.
// Animation only - no authentication logic here (see login.js).
(function () {
    var stage = document.querySelector('.scene-stage');
    if (!stage) return;
    var scenes = Array.prototype.slice.call(stage.querySelectorAll('.scene'));
    var tabs = Array.prototype.slice.call(document.querySelectorAll('.scene-tab'));
    var reduce = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    var keys = scenes.map(function (s) { return s.getAttribute('data-scene'); });
    var params = new URLSearchParams(window.location.search);
    var fromLink = params.get('type');
    var base = keys.indexOf(fromLink) >= 0 ? fromLink : keys[0];
    var current = keys[0], timer = null, userTouched = false;

    function fitArt() {
        var w = stage.clientWidth;
        if (w) stage.style.setProperty('--s', Math.min(1, w / 460));
    }

    function show(key) {
        if (keys.indexOf(key) < 0 || key === current) return;
        current = key;
        scenes.forEach(function (s) {
            var on = s.getAttribute('data-scene') === key;
            s.classList.toggle('is-active', on);
            s.setAttribute('aria-hidden', on ? 'false' : 'true');
        });
        tabs.forEach(function (t) {
            var on = t.getAttribute('data-scene-tab') === key;
            t.classList.toggle('is-active', on);
            t.setAttribute('aria-selected', on ? 'true' : 'false');
        });
    }

    function stopAutoplay() {
        userTouched = true;
        stage.classList.remove('autoplay');
        if (timer) { clearInterval(timer); timer = null; }
    }

    function startAutoplay() {
        if (reduce || userTouched || keys.length < 2 || fromLink) return;
        stage.classList.add('autoplay');
        timer = setInterval(function () {
            show(keys[(keys.indexOf(current) + 1) % keys.length]);
            // restart the progress bar on the new tab
            stage.classList.remove('autoplay'); void stage.offsetWidth; stage.classList.add('autoplay');
        }, 7000);
    }

    // audience tabs
    tabs.forEach(function (t) {
        t.addEventListener('click', function () {
            stopAutoplay(); base = t.getAttribute('data-scene-tab'); show(base);
            document.dispatchEvent(new CustomEvent('homemind:role', { detail: base }));
        });
    });

    // choosing a role in the picker previews that audience on the left
    Array.prototype.forEach.call(document.querySelectorAll('.role-picker input'), function (input) {
        input.addEventListener('change', function () {
            stopAutoplay(); base = input.value; show(base);
        });
    });

    // account type on the register form
    var accountType = document.getElementById('accountType');
    if (accountType) {
        accountType.addEventListener('change', function () {
            stopAutoplay();
            if (keys.indexOf(accountType.value) >= 0) { base = accountType.value; show(base); }
        });
        if (keys.indexOf(accountType.value) >= 0) base = accountType.value;
    }

    // opening the register view: show the scene that matches the chosen type
    var showSignup = document.getElementById('showSignup');
    if (showSignup) showSignup.addEventListener('click', function () {
        stopAutoplay();
        if (accountType && keys.indexOf(accountType.value) >= 0) { base = accountType.value; show(base); }
    });

    // reset password: play the "link sent" animation (the demo does not send an email)
    var resetForm = document.querySelector('[data-reset-form]');
    if (resetForm) resetForm.addEventListener('submit', function (event) {
        event.preventDefault();
        if (!resetForm.checkValidity()) { resetForm.reportValidity(); return; }
        var scene = stage.querySelector('.scene-recovery');
        if (scene) scene.classList.add('sent');
        var view = resetForm.closest('.auth-view');
        if (view) view.classList.add('is-sent');
        var button = resetForm.querySelector('button[type="submit"]');
        if (button) button.firstChild.textContent = 'Link sent ';
    });

    if (base !== current) show(base);
    fitArt();
    window.addEventListener('resize', fitArt);
    if (window.ResizeObserver) new ResizeObserver(fitArt).observe(stage);
})();