(() => {
  document.querySelectorAll('[data-estimate-workflow]').forEach(root => {
    const panels = [...root.querySelectorAll('[data-estimate-panel]')];
    function show(id) {
      const tab = root.querySelector('.pay-steps [data-estimate-tab="' + id + '"]');
      if (!tab || tab.disabled) return;
      panels.forEach(p => p.hidden = p.dataset.estimatePanel !== id);
      root.querySelectorAll('.pay-steps [data-estimate-tab]').forEach(b => {
        b.setAttribute('aria-expanded', String(b.dataset.estimateTab === id));
        b.closest('li').classList.toggle('now', b.dataset.estimateTab === id);
      });
    }
    root.querySelectorAll('[data-estimate-tab]').forEach(b => b.addEventListener('click', () => show(b.dataset.estimateTab)));
    show(root.dataset.initialPanel);
    let busy = false;
    // Refresh state without discarding an entered rejection reason or a pending submit.
    const dirty = () => !!root.querySelector('[name="reason"]')?.value;
    root.querySelectorAll('form').forEach(f => f.addEventListener('submit', () => busy = true));
    if (root.dataset.trackingUrl) setInterval(async () => {
      if (busy || document.hidden || dirty()) return;
      busy = true;
      try {
        const response = await fetch(root.dataset.trackingUrl, {cache:'no-store'});
        if (response.ok && (await response.json()).version !== root.dataset.workflowVersion) location.reload();
      } catch {} finally { busy = false; }
    }, 10000);
  });
})();
