// On this site JavaScript is used ONLY for animation (no logic).

// 1) Cards fade up when they scroll into view
var cards = document.querySelectorAll(
    ".stat-card, .panel, .job-card, .site-card, .tech-card, .notif-item, .welcome-section, .quick-link-card, .device-card, .device-stat-card, .service-item, .service-card, .notification-card, .summary-card, .summary-item, .information-card, .action-card, .policy-card"
);

var observer = new IntersectionObserver(function (entries) {
    entries.forEach(function (entry) {
        if (entry.isIntersecting) {
            entry.target.classList.add("show");
            observer.unobserve(entry.target);
        }
    });
}, { threshold: 0.15 });

cards.forEach(function (card, index) {
    card.classList.add("reveal");
    card.style.transitionDelay = (index % 4) * 80 + "ms";
    card.style.animationDelay = (index % 4) * 80 + "ms";
    observer.observe(card);
});

// 2) Numbers count up (put data-count="128" on the element; the real number stays in the HTML)
document.querySelectorAll("[data-count]").forEach(function (el) {
    var target = Number(el.dataset.count);
    var decimals = Number(el.dataset.decimals || 0);
    var startTime = null;

    function step(time) {
        if (!startTime) { startTime = time; }
        var progress = Math.min((time - startTime) / 1000, 1);
        el.textContent = (target * progress).toLocaleString("en", {
            minimumFractionDigits: decimals,
            maximumFractionDigits: decimals
        });
        if (progress < 1) { requestAnimationFrame(step); }
    }
    requestAnimationFrame(step);
});

// 3) Navbar gets a shadow when the page is scrolled
var nav = document.querySelector(".app-nav");
if (nav) {
    window.addEventListener("scroll", function () {
        nav.classList.toggle("scrolled", window.scrollY > 10);
    });
}

// 4) Smooth page change: the page fades out, then the next page opens
document.querySelectorAll("a[href]").forEach(function (link) {
    link.addEventListener("click", function (e) {
        var href = link.getAttribute("href");
        var isPage = href && href.charAt(0) !== "#" && href.indexOf("http") !== 0 && href.indexOf("mailto") !== 0;
        if (!isPage || e.defaultPrevented || link.target || link.hasAttribute("download") || link.dataset.noTransition != null || !["http:", "https:"].includes(link.protocol) || e.ctrlKey || e.metaKey || e.shiftKey || e.altKey) { return; }

        e.preventDefault();
        document.body.classList.add("leaving");
        setTimeout(function () { window.location.href = link.href; }, 180);
    });
});

// the back button must not show a faded page
window.addEventListener("pageshow", function () {
    document.body.classList.remove("leaving");
});

// 5) Ripple circle where a button is pressed
document.querySelectorAll(".primary-action, .primary-button, .btn-primary-custom, .btn-outline-custom, .back-button, .mark-read-button, .warranty-button, .app-cta").forEach(function (btn) {
    btn.addEventListener("pointerdown", function (e) {
        var rect = btn.getBoundingClientRect();
        var circle = document.createElement("span");
        circle.className = "ripple";
        circle.style.left = e.clientX - rect.left + "px";
        circle.style.top = e.clientY - rect.top + "px";
        btn.appendChild(circle);
        setTimeout(function () { circle.remove(); }, 600);
    });
});
