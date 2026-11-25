/* Agent warranty requests: show only the section that matches the coverage decision.
   Covered            -> Assign Technician
   Not covered /
   Cannot fix it      -> Reason + Submit Result */
(function () {
  const radios = document.querySelectorAll('input[name="coverage"]');
  const assignPanel = document.querySelector('.assign-panel');
  const unresolvedPanel = document.getElementById('unable-to-resolve');
  if (!radios.length || !assignPanel || !unresolvedPanel) return;
  if (new URLSearchParams(location.search).get('completed') === '1') return;

  const eyebrow = unresolvedPanel.querySelector('.eyebrow');
  const title = unresolvedPanel.querySelector('h3');
  const titles = {
    not_covered: ['NOT COVERED', 'Not covered'],
    cannot_fix: ['COVERED, BUT THE CENTER CANNOT FIX IT', 'Covered, but we cannot fix it']
  };

  function apply() {
    const chosen = document.querySelector('input[name="coverage"]:checked');
    const covered = !chosen || chosen.value === 'covered';
    assignPanel.hidden = !covered;
    unresolvedPanel.hidden = covered;
    if (!covered && titles[chosen.value]) {
      if (eyebrow) eyebrow.textContent = titles[chosen.value][0];
      if (title) {
        const icon = title.querySelector('i');
        title.textContent = ' ' + titles[chosen.value][1];
        if (icon) title.prepend(icon);
      }
    }
  }
  radios.forEach(r => r.addEventListener('change', apply));
  apply();
})();
