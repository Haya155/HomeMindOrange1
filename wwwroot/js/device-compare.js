(function () {
  const form = document.getElementById('deviceCompareForm');
  if (!form) return;
  const deviceOne = document.getElementById('compareDeviceOne');
  const deviceTwo = document.getElementById('compareDeviceTwo');
  const repairOne = document.getElementById('repairCostOne');
  const replaceOne = document.getElementById('replaceCostOne');
  const repairTwo = document.getElementById('repairCostTwo');
  const replaceTwo = document.getElementById('replaceCostTwo');
  const results = document.getElementById('compareResults');

  function money(value) {
    return new Intl.NumberFormat('en-JO', { style: 'currency', currency: 'JOD', maximumFractionDigits: 2 }).format(value);
  }
  function resultMarkup(deviceName, repairCost, replaceCost) {
    const ratio = repairCost / replaceCost;
    const repairBetter = ratio < 0.4;
    const verdict = repairBetter ? 'Repair is the more economical option' : 'Consider replacing this device';
    const saved = Math.max(0, replaceCost - repairCost);
    const card = document.createElement('article');
    card.className = 'compare-result-card';
    const header = document.createElement('div'); header.className = 'compare-result-header';
    const name = document.createElement('h3'); name.textContent = deviceName;
    const verdictBadge = document.createElement('span'); verdictBadge.className = 'compare-verdict' + (repairBetter ? ' is-repair' : ' is-replace'); verdictBadge.textContent = verdict;
    header.append(name, verdictBadge);
    const values = document.createElement('div'); values.className = 'compare-result-values';
    [[ 'Repair', repairCost ], [ 'Replace', replaceCost ]].forEach(([label, value]) => {
      const cell = document.createElement('div'); cell.className = 'compare-result-value';
      const caption = document.createElement('span'); caption.textContent = label;
      const amount = document.createElement('strong'); amount.textContent = money(value);
      cell.append(caption, amount); values.appendChild(cell);
    });
    const ratioText = document.createElement('p'); ratioText.className = 'compare-result-note';
    ratioText.textContent = 'Repair estimate is ' + Math.round(ratio * 100) + '% of the replacement cost.' + (saved > 0 ? ' Estimated difference: ' + money(saved) + '.' : '');
    card.append(header, values, ratioText);
    return card;
  }

  form.addEventListener('submit', function (event) {
    event.preventDefault();
    if (deviceOne.value === deviceTwo.value) {
      window.alert('Please choose two different devices.');
      deviceTwo.focus();
      return;
    }
    const values = [repairOne, replaceOne, repairTwo, replaceTwo].map(input => Number(input.value));
    if (values.some(value => !Number.isFinite(value) || value <= 0)) {
      window.alert('Enter a repair estimate and a replacement price for both devices.');
      return;
    }
    const labelOne = deviceOne.options[deviceOne.selectedIndex].textContent.trim();
    const labelTwo = deviceTwo.options[deviceTwo.selectedIndex].textContent.trim();
    const outputOne = resultMarkup(labelOne, values[0], values[1]);
    const outputTwo = resultMarkup(labelTwo, values[2], values[3]);
    const oldOne = document.getElementById('compareResultOne');
    const oldTwo = document.getElementById('compareResultTwo');
    oldOne.replaceWith(outputOne); outputOne.id = 'compareResultOne';
    oldTwo.replaceWith(outputTwo); outputTwo.id = 'compareResultTwo';
    results.hidden = false;
    results.scrollIntoView({ behavior: 'smooth', block: 'start' });
  });

  document.getElementById('resetCompare')?.addEventListener('click', function () {
    results.hidden = true;
    form.scrollIntoView({ behavior: 'smooth', block: 'start' });
  });
})();
