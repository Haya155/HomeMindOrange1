(() => {
 document.querySelectorAll('.hm-specialty:not([data-ready])').forEach(root => {
  root.dataset.ready = 'true';
  const details = root.querySelector('details'), chips = root.querySelector('.hm-chips');
  const inputs = [...root.querySelectorAll('input[type=checkbox]')];
  function render() {
   chips.replaceChildren();
   const chosen = inputs.filter(x => x.checked);
   if (!chosen.length) chips.textContent = 'Choose specialties';
   chosen.slice(0,2).forEach(input => {
    const chip = document.createElement('button'); chip.type = 'button'; chip.className = 'hm-chip';
    const name = input.nextElementSibling.textContent; chip.textContent = name + ' ×';
    chip.setAttribute('aria-label', 'Remove ' + name);
    chip.addEventListener('click', e => { e.preventDefault(); e.stopPropagation(); input.checked = false; render(); details.querySelector('summary').focus(); });
    chips.append(chip);
   });
   if(chosen.length > 2) { const more = document.createElement('span'); more.textContent = '+' + (chosen.length-2); chips.append(more); }
  }
  inputs.forEach(x => x.addEventListener('change', render));
  root.querySelector('input[type=search]').addEventListener('input', e => inputs.forEach(x => x.closest('label').hidden = !x.nextElementSibling.textContent.toLowerCase().includes(e.target.value.toLowerCase())));
  document.addEventListener('click', e => { if (!root.contains(e.target)) details.open = false; });
  root.addEventListener('keydown', e => { if(e.key === 'Escape') { details.open = false; details.querySelector('summary').focus(); } });
  render();
 });
})();
