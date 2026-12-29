(() => {
    let busy = false;
    async function check() {
        if (document.hidden || busy || document.activeElement?.matches('input,textarea,select,button')) return;
        busy = true;
        try {
            const rows = [...document.querySelectorAll('[data-tech-id]')];
            const changes = await Promise.all(rows.map(async row => {
                try {
                    const result = await fetch('/technician-active-services/tracking/' + encodeURIComponent(row.dataset.techId), {cache:'no-store'});
                    if (!result.ok) return false;
                    const data = await result.json();
                    return data.version !== row.dataset.techVersion;
                } catch { return false; }
            }));
            if (changes.some(Boolean) && !document.activeElement?.matches('input,textarea,select,button')) location.reload();
        } finally { busy = false; }
    }
    setInterval(check, 10000);
})();
