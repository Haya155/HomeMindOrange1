// Keep the provider actions and modal logic intact. Only enhance native dialog support.
(() => {
    "use strict";
    if (!document.body.classList.contains("hm-admin-modern")) return;
    document.querySelectorAll("dialog").forEach(dialog => {
        if (typeof dialog.showModal === "function") return;
        dialog.showModal = () => dialog.setAttribute("open", "");
        dialog.close = () => dialog.removeAttribute("open");
        dialog.querySelectorAll('form[method="dialog"]').forEach(form => form.addEventListener("submit", event => {
            event.preventDefault(); dialog.close();
        }));
    });
})();
