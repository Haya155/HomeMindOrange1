// Shared progressive enhancement: the original select remains the source of truth.
(() => {
  const ar = document.documentElement.lang.toLowerCase().startsWith('ar');
  const t = (en, arabic) => ar ? arabic : en;
  const label = state => state === 'active' ? t('Under warranty','تحت الكفالة') :
    state === 'expired' ? t('Warranty expired','الكفالة منتهية') : t('Warranty not recorded','الكفالة غير مسجلة');
  const warranty = (end, today) => end && today ? (String(end).slice(0,10) >= today ? 'active' : 'expired') : 'unknown';
  const el = (tag, cls, text) => { const node = document.createElement(tag); if(cls) node.className=cls; if(text) node.textContent=text; return node; };
  function badge(state) {
    const node=el('span','hm-device-state',label(state)); node.dataset.state=state || 'unknown'; return node;
  }
  let nextId=0;
  function enhance(select) {
    if (!select || select.dataset.hmPickerReady) return;
    const root=select.closest('.hm-device-picker');
    if (!root) return;
    select.dataset.hmPickerReady='true';
    const toggle=el('button','hm-device-trigger'); toggle.type='button';
    const popup=el('div','hm-device-menu'); popup.id='hm-device-menu-'+(++nextId);popup.hidden=true;
    toggle.setAttribute('aria-controls',popup.id);toggle.setAttribute('aria-expanded','false');
    const search=el('input','hm-device-search');search.type='search';search.placeholder=t('Search devices…','ابحث عن جهاز…');search.setAttribute('aria-label',search.placeholder);
    const list=el('div','hm-device-options');popup.append(search,list);root.append(toggle,popup);
    select.hidden=true;select.tabIndex=-1;root.classList.add('is-enhanced');
    const originalLabel=select.id && document.querySelector('label[for="'+select.id+'"]');
    if(originalLabel){toggle.id=select.id+'Picker';originalLabel.htmlFor=toggle.id;}
    const name=o=>o.dataset.name || o.textContent;
    function render() {
      const o=select.selectedOptions[0];
      toggle.replaceChildren(el('span','hm-device-name',o?.value ? name(o) : t('Choose device','اختر الجهاز')));
      if(o?.value)toggle.append(badge(o.dataset.warranty));
      toggle.append(el('span','hm-device-chevron','⌄'));
      toggle.disabled=select.disabled;
      toggle.setAttribute('aria-label',o?.value ? name(o)+' — '+label(o.dataset.warranty) : t('Choose device','اختر الجهاز'));
      if(select.disabled)close();
    }
    function rows() {
      list.replaceChildren();
      const q=search.value.trim().toLocaleLowerCase();
      const options=[...select.options].filter(o=>o.value && !o.disabled && name(o).toLocaleLowerCase().includes(q));
      for(const o of options){
        const b=el('button','hm-device-option');b.type='button';b.setAttribute('aria-pressed',String(o.value===select.value));
        b.append(el('span','hm-device-name',name(o)),badge(o.dataset.warranty));
        b.addEventListener('click',()=>{const changed=select.value!==o.value;select.value=o.value;close(true);render();if(changed)select.dispatchEvent(new Event('change',{bubbles:true}));});
        list.append(b);
      }
      if(!options.length)list.append(el('p','hm-device-empty',t('No devices found.','لا توجد أجهزة مطابقة.')));
    }
    function close(focus=false){popup.hidden=true;toggle.setAttribute('aria-expanded','false');root.classList.remove('is-open');if(focus&&!toggle.disabled)toggle.focus();}
    function open(){if(select.disabled)return;search.value='';rows();popup.hidden=false;toggle.setAttribute('aria-expanded','true');root.classList.add('is-open');search.focus();}
    toggle.addEventListener('click',()=>popup.hidden?open():close());
    search.addEventListener('input',rows);
    root.addEventListener('keydown',e=>{
      if(e.key==='Escape'&&!popup.hidden){e.preventDefault();close(true);}
      if(e.key==='ArrowDown'&&!popup.hidden){e.preventDefault();const options=[...list.querySelectorAll('button')];options[Math.min(options.length-1,options.indexOf(document.activeElement)+1)]?.focus();}
      if(e.key==='ArrowUp'&&!popup.hidden){e.preventDefault();const options=[...list.querySelectorAll('button')];const i=options.indexOf(document.activeElement);if(i>0)options[i-1].focus();else search.focus();}
    });
    root.addEventListener('focusout',e=>{if(e.relatedTarget&&!root.contains(e.relatedTarget))close();});
    select.addEventListener('change',()=>{render();if(!popup.hidden)rows();});
    new MutationObserver(()=>{render();if(!popup.hidden)rows();}).observe(select,{attributes:true,childList:true,subtree:true,attributeFilter:['disabled','selected','data-warranty']});
    render();
  }
  window.HmDevicePicker={enhance,label,warranty};
  document.querySelectorAll('.hm-device-picker select').forEach(enhance);
})();
