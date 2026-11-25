// Keeps the "Active & Pending Services" list short. Services that need the customer's action
// (status "pending") and a deep-linked service are always visible; the rest sit behind a toggle.
(function () {
  var list = document.querySelector('.service-list');
  if (!list) return;
  var LIMIT = 3, open = false;
  var wanted = new URLSearchParams(location.search).get('serviceId');
  var btn = document.createElement('button');
  btn.type = 'button'; btn.className = 'show-more'; btn.setAttribute('aria-expanded', 'false');
  list.insertAdjacentElement('afterend', btn);

  function idOf(el) { var n = el.dataset.serviceId ? el : el.querySelector('[data-service-id]'); return n ? n.dataset.serviceId : ''; }
  function mustShow(el) { return !!el.querySelector('.status.pending') || (!!wanted && idOf(el) === wanted); }

  function apply() {
    var items = [].slice.call(list.children), must = items.map(mustShow);
    var room = Math.max(0, LIMIT - must.filter(Boolean).length), extra = 0;
    items.forEach(function (el, i) {
      var byRule = must[i] || room-- > 0;
      if (!byRule) extra++;
      el.toggleAttribute('hidden', !open && !byRule);
    });
    btn.toggleAttribute('hidden', extra === 0);
    btn.setAttribute('aria-expanded', String(open));
    btn.textContent = open ? 'Show fewer services' : 'Show ' + extra + ' more ' + (extra === 1 ? 'service' : 'services');
  }
  btn.addEventListener('click', function () { open = !open; apply(); });
  new MutationObserver(apply).observe(list, { childList: true });
  apply();
})();
