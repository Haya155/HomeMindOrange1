/*
 * HOMEmind - front-end demo actions
 *
 * Small, backend-free behaviour for buttons that will later call the API.
 * Every handler is driven by data-* attributes so the HTML shows what the
 * backend call will be (data-api="POST /api/..." is documentation only).
 *
 *   data-toast="text"          show a short confirmation message
 *   data-set-badge="Text|cls"  change the badge text/class inside the closest card/row
 *   data-hide-card             hide the closest card after the click
 *   data-disable               disable the clicked button after the click
 *   data-reveal="#id"          reveal a hidden box (decline reason, rejection note, ...)
 *   data-action="confirm-decline" confirm the reason box and hide the card
 */
(function () {
  'use strict';

  function toast(message) {
    const old = document.querySelector('.hm-toast');
    if (old) old.remove();
    const el = document.createElement('div');
    el.className = 'hm-toast';
    el.setAttribute('role', 'status');
    el.textContent = message;
    document.body.appendChild(el);
    setTimeout(function () { el.remove(); }, 3800);
  }

  function container(el) {
    return el.closest('.job-card, .request-card, .service-card, .panel, .wf-card, tr, article') || el.parentElement;
  }

  document.addEventListener('click', function (event) {
    const trigger = event.target.closest('[data-toast],[data-set-badge],[data-hide-card],[data-reveal],[data-action="confirm-decline"],[data-disable]');
    if (!trigger) return;

    if (trigger.tagName === 'A' && (trigger.getAttribute('href') || '#').charAt(0) === '#') event.preventDefault();

    const reveal = trigger.getAttribute('data-reveal');
    if (reveal) {
      const box = (container(trigger) || document).querySelector(reveal) || document.querySelector(reveal);
      if (box) box.classList.toggle('show');
      return;
    }

    const card = container(trigger);

    const badgeSpec = trigger.getAttribute('data-set-badge');
    if (badgeSpec && card) {
      const parts = badgeSpec.split('|');
      const badge = card.querySelector('.badge, .hm-chip');
      if (badge) {
        badge.textContent = parts[0];
        if (parts[1]) badge.className = parts[1];
      }
      card.querySelectorAll('.job-actions [data-set-badge], .request-actions [data-set-badge]').forEach(function (b) { b.remove(); });
    }

    if (trigger.hasAttribute('data-hide-card') || trigger.getAttribute('data-action') === 'confirm-decline') {
      if (card) card.hidden = true;
    }

    if (trigger.hasAttribute('data-disable')) {
      trigger.disabled = true;
      trigger.setAttribute('aria-disabled', 'true');
    }

    const message = trigger.getAttribute('data-toast');
    if (message) toast(message);
  });

  window.HM_TOAST = toast;
})();
