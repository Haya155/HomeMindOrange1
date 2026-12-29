(() => {
    'use strict';
    const root = document.querySelector('.hm-audit[data-audit-zone]');
    if (!root || typeof Intl === 'undefined' || !Intl.DateTimeFormat) return;
    let deviceZone, formatter, zone;
    try {
        deviceZone = Intl.DateTimeFormat().resolvedOptions().timeZone;
        if (!deviceZone) return;
        // Preserve the zone used for server-side date filtering when following a link.
        zone = root.dataset.auditZone || deviceZone;
        formatter = new Intl.DateTimeFormat('en-GB', {
            timeZone: zone, calendar: 'gregory', numberingSystem: 'latn',
            year: 'numeric', month: '2-digit', day: '2-digit',
            hour: '2-digit', minute: '2-digit', second: '2-digit', hourCycle: 'h23'
        });
    } catch {
        // Server-rendered time and its explicitly labelled zone remain visible.
        return;
    }
    if (typeof formatter.formatToParts !== 'function') return;
    root.querySelectorAll('time[data-audit-time]').forEach(element => {
        const value = new Date(element.getAttribute('datetime'));
        if (!Number.isFinite(value.getTime())) return;
        const parts = {};
        formatter.formatToParts(value).forEach(part => { parts[part.type] = part.value; });
        element.textContent = `${parts.year}-${parts.month}-${parts.day} ${parts.hour}:${parts.minute}:${parts.second}`;
    });
    root.querySelectorAll('[data-audit-zone-note]').forEach(note => {
        note.textContent = zone === deviceZone ? note.dataset.localLabel : `${note.dataset.zoneLabel} ${zone}`;
    });
    const field = root.querySelector('input[name="timeZone"]');
    if (field) field.value = zone;
    // Details' back link is outside the audit panel, so find named navigation links document-wide.
    document.querySelectorAll('[data-audit-zone-link]').forEach(link => {
        const target = new URL(link.href, window.location.href);
        if (target.origin !== window.location.origin) return;
        target.searchParams.set('timeZone', zone);
        link.href = target.href;
    });
})();
