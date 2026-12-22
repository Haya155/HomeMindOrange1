(()=>{const buttons=[...document.querySelectorAll('.hm-theme-toggle')];if(!buttons.length)return;const root=document.documentElement;function sync(){const dark=root.dataset.hmTheme==='dark';root.dataset.bsTheme=root.dataset.hmTheme;buttons.forEach(b=>{const label=dark?b.dataset.light:b.dataset.dark;b.textContent=dark?'☀':'☾';b.title=label;b.setAttribute('aria-label',label);b.setAttribute('aria-pressed',String(dark));});}buttons.forEach(b=>b.addEventListener('click',()=>{root.dataset.hmTheme=root.dataset.hmTheme==='dark'?'light':'dark';try{localStorage.setItem('hm-theme',root.dataset.hmTheme)}catch{}sync()}));sync()})();

// Shared responsive navigation; preserve original links, forms and role checks.
(()=>{
 const small=matchMedia('(max-width:1199px)');
 document.querySelectorAll('.app-nav-inner').forEach((bar,i)=>{
  const nav=bar.querySelector('.app-links'); if(!nav)return;
  const b=document.createElement('button'); b.type='button';b.className='hm-nav-burger';
  nav.id=nav.id||'hm-role-navigation-'+i;b.setAttribute('aria-controls',nav.id);
  b.innerHTML='<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" aria-hidden="true"><path d="M4 6h16M4 12h16M4 18h16"/></svg>';
  bar.insertBefore(b,bar.firstChild);
  function set(open){nav.classList.toggle('hm-nav-open',open);b.setAttribute('aria-expanded',String(open));b.setAttribute('aria-label',document.documentElement.dir==='rtl'?(open?'إغلاق القائمة':'فتح القائمة'):(open?'Close menu':'Open menu'));}
  // Preserve destinations that previously existed only in the bottom menu.
  const existing=new Set([...bar.querySelectorAll('a[href]')].map(a=>a.href));
  document.querySelectorAll('.app-tabbar a[href], .more-sheet a[href]').forEach(a=>{
   if(existing.has(a.href)||a.classList.contains('danger'))return;
   const link=a.cloneNode(true);link.className='app-link hm-mobile-extra';nav.appendChild(link);existing.add(a.href);
  });
  document.body.classList.add('hm-burger-ready');
  set(false);b.addEventListener('click',()=>set(!nav.classList.contains('hm-nav-open')));
  document.addEventListener('click',e=>{if(!bar.contains(e.target))set(false);});
  document.addEventListener('keydown',e=>{if(e.key==='Escape'&&nav.classList.contains('hm-nav-open')){set(false);b.focus();}});
  small.addEventListener('change',()=>set(false));
 });
})();
