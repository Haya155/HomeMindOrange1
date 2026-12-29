const profileElements = document.querySelectorAll(
    ".profile-overview, .profile-card, .account-note"
);

profileElements.forEach(function (element, index) {

    element.style.opacity = "0";
    element.style.transform = "translateY(20px)";

    setTimeout(function () {

        element.style.transition = "opacity 0.5s ease, transform 0.5s ease";

        element.style.opacity = "1";
        element.style.transform = "translateY(0)";

    }, index * 150);

});
document.addEventListener('DOMContentLoaded', () => {
    const tabs = [...document.querySelectorAll('[data-profile-tab]')];
    const panels = [...document.querySelectorAll('[data-profile-panel]')];
    if (!tabs.length) return;
    function activate(name) {
        tabs.forEach(tab => {
            const selected = tab.dataset.profileTab === name;
            tab.classList.toggle('active', selected);
            tab.setAttribute('aria-selected', String(selected));
        });
        panels.forEach(panel => {
            panel.hidden = panel.dataset.profilePanel !== name;
            panel.classList.toggle('active', !panel.hidden);
        });
    }
    tabs.forEach(tab => tab.addEventListener('click', () => activate(tab.dataset.profileTab)));
    activate(document.querySelector('.profile-tab-content')?.dataset.initialTab || 'personal');
});
