try { document.documentElement.dataset.hmTheme = localStorage.getItem('hm-theme') === 'dark' ? 'dark' : 'light'; } catch { document.documentElement.dataset.hmTheme = 'light'; }
document.documentElement.dataset.bsTheme = document.documentElement.dataset.hmTheme;
