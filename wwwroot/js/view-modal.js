(function () {
  const excluded = new Set([
    'view all', 'view full history', 'view reports', 'view service requests',
    'view devices', 'view my devices', 'view warranty details', 'view location'
  ]);

  const dialog = document.createElement('dialog');
  dialog.className = 'hm-view-dialog';
  dialog.setAttribute('aria-label', 'Details');
  dialog.innerHTML = `
    <div class="hm-view-dialog__bar">
      <div class="hm-view-dialog__title">Details</div>
      <button class="hm-view-dialog__close" type="button" aria-label="Close details">&times;</button>
    </div>
    <iframe class="hm-view-dialog__frame" title="Details" loading="eager"></iframe>`;
  document.body.appendChild(dialog);

  const titleEl = dialog.querySelector('.hm-view-dialog__title');
  const frame = dialog.querySelector('iframe');
  const closeButton = dialog.querySelector('.hm-view-dialog__close');

  function compactTargetPage() {
    try {
      const doc = frame.contentDocument;
      if (!doc) return;
      const heading = doc.querySelector('main h1, .main-content h1, main h2, .main-content h2');
      if (heading && heading.textContent.trim()) titleEl.textContent = heading.textContent.trim();
      const style = doc.createElement('style');
      style.textContent = `
        html, body { min-height: 100% !important; background: ${document.body.classList.contains("role-individual") ? "var(--c-page, #F7FAFC)" : "#F7FAFC"} !important; }
        body { overflow-x: hidden !important; }
        .app-nav, .home-navbar, .app-footer, .home-footer, .services-footer,
        .hm-services-footer, footer, .mobile-tabbar, .mobile-bottom-nav,
        .sidebar, .menu-burger, .menu-overlay { display: none !important; }
        body.app-page .dashboard-layout, .dashboard-layout { display: block !important; min-height: 0 !important; }
        body.app-page .main-content, main.main-content, main { width: 100% !important; max-width: none !important; margin: 0 !important; padding: 22px !important; animation: none !important; }
        .page-stack { max-width: none !important; }
        .page-header { margin-top: 0 !important; }
        @media(max-width:640px) { body.app-page .main-content, main.main-content, main { padding: 14px !important; } }
      `;
      doc.head.appendChild(style);
    } catch (error) {
      // When opened from file://, browser isolation can block iframe styling.
      // The destination still remains visible inside the popup.
    }
  }

  function openPopup(url, label) {
    titleEl.textContent = label || 'Details';
    frame.src = url;
    if (typeof dialog.showModal === 'function') dialog.showModal();
    else window.location.href = url;
  }

  closeButton.addEventListener('click', function () { dialog.close(); });
  dialog.addEventListener('click', function (event) {
    if (event.target === dialog) dialog.close();
  });
  frame.addEventListener('load', compactTargetPage);

  document.addEventListener('click', function (event) {
    const previewButton = event.target.closest('[data-preview-title]');
    if (previewButton) {
      const previewTitle = previewButton.getAttribute('data-preview-title') || 'Document';
      const previewMessage = previewButton.getAttribute('data-preview-message') || 'No preview is available.';
      titleEl.textContent = previewTitle;
      frame.srcdoc = `<!doctype html><html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><style>body{margin:0;min-height:100vh;display:grid;place-items:center;padding:24px;background:#F7FAFC;font-family:Inter,Arial,sans-serif;color:#526579}.preview{max-width:440px;padding:30px;text-align:center;border:1px solid #E2EAF0;border-radius:16px;background:#fff}.preview i{display:block;margin-bottom:12px;color:#2A9D8F;font-size:30px}.preview strong{display:block;margin-bottom:7px;color:#123B5D;font-size:16px}.preview p{margin:0;font-size:13px;line-height:1.7}</style></head><body><div class="preview"><i>▤</i><strong>${previewTitle.replace(/[<>]/g, '')}</strong><p>${previewMessage.replace(/[<>]/g, '')}</p></div></body></html>`;
      if (typeof dialog.showModal === 'function') dialog.showModal();
      return;
    }

    const link = event.target.closest('a[href]');
    if (!link || link.target === '_blank' || link.hasAttribute('download')) return;
    const label = (link.innerText || link.textContent || '').replace(/\s+/g, ' ').trim().toLowerCase();
    if (!label.startsWith('view') || excluded.has(label)) return;
    const href = link.getAttribute('href');
    if (!href || href === '#' || href.startsWith('#') || href.startsWith('mailto:') || href.startsWith('tel:')) return;
    let url;
    try { url = new URL(href, window.location.href); } catch (error) { return; }
    if (url.origin !== window.location.origin) return;
    event.preventDefault();
    openPopup(url.href, link.innerText.replace(/\s+/g, ' ').trim());
  });
})();
