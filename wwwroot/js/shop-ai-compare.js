(() => {
    const panel = document.querySelector('.shop-ai-compare');
    if (!panel) return;
    const form = panel.querySelector('form'), button = form.querySelector('button'), buttonText = button.querySelector('span');
    const message = panel.querySelector('.shop-ai-message'), result = panel.querySelector('.shop-ai-result');
    const evidence = panel.querySelector('.shop-ai-evidence'), names = JSON.parse(panel.dataset.productNames);
    const headers = [...document.querySelectorAll('.shop-compare-table [data-product-id]')];
    form.addEventListener('submit', async event => {
        event.preventDefault();
        if (button.disabled || !form.reportValidity()) return;
        const data = new FormData(form);
        const budget = data.get('budget');
        button.disabled = true;
        buttonText.textContent = panel.dataset.loading;
        message.hidden = false;
        message.textContent = panel.dataset.loading;
        result.hidden = true;
        evidence.replaceChildren();
        headers.forEach(header => header.classList.remove('shop-ai-chosen'));
        try {
            const response = await fetch(form.action, {
                method: 'POST',
                credentials: 'same-origin',
                headers: { 'Content-Type': 'application/json', 'Accept': 'application/json',
                    'RequestVerificationToken': String(data.get('__RequestVerificationToken')) },
                body: JSON.stringify({ ids: data.getAll('ids').map(Number), priority: data.get('priority'),
                    budget: budget === '' ? null : Number(budget) })
            });
            const content = response.headers.get('content-type') || '';
            if (!content.includes('application/json')) throw new Error(panel.dataset.error);
            const model = await response.json();
            if (!response.ok) throw new Error(model.message || panel.dataset.error);
            panel.querySelector('.shop-ai-result-label').textContent = model.recommendedId == null ? panel.dataset.noChoice : panel.dataset.recommended;
            panel.querySelector('.shop-ai-winner').textContent = model.name || '';
            panel.querySelector('.shop-ai-winner').hidden = !model.name;
            panel.querySelector('.shop-ai-summary').textContent = model.summary;
            for (const [id, name] of Object.entries(names)) {
                const facts = model.evidence.filter(f => String(f.productId) === id);
                if (!facts.length) continue;
                const card = document.createElement('div');
                card.className = 'shop-ai-facts' + (String(model.recommendedId) === id ? ' is-chosen' : '');
                const title = document.createElement('h4');
                title.textContent = name;
                card.append(title);
                const list = document.createElement('dl');
                for (const fact of facts) {
                    const label = document.createElement('dt'), value = document.createElement('dd');
                    label.textContent = fact.label;
                    value.textContent = fact.value;
                    list.append(label, value);
                }
                card.append(list);
                evidence.append(card);
            }
            headers.forEach(header => header.classList.toggle('shop-ai-chosen', header.dataset.productId === String(model.recommendedId)));
            message.hidden = true;
            result.hidden = false;
        } catch (error) {
            message.textContent = error.message === 'Failed to fetch' ? panel.dataset.error : error.message || panel.dataset.error;
        } finally {
            button.disabled = false;
            buttonText.textContent = panel.dataset.idle;
        }
    });
})();
