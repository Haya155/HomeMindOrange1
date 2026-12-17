(()=>{const hero=document.querySelector('.hm-hero');if(!hero)return;
const still=matchMedia('(prefers-reduced-motion: reduce)').matches;
/* rotating headline word */
const ems=[...hero.querySelectorAll('.hm-rot em')];let r=0;
if(!still&&ems.length>1)setInterval(()=>{const a=ems[r];r=(r+1)%ems.length;const b=ems[r];a.classList.add('out');a.classList.remove('on');setTimeout(()=>{a.classList.remove('out');b.classList.add('on')},180)},2600);
/* mouse parallax */
if(!still&&matchMedia('(hover:hover)').matches)hero.addEventListener('pointermove',e=>{const b=hero.getBoundingClientRect();hero.style.setProperty('--mx',((e.clientX-b.left)/b.width-.5)*2);hero.style.setProperty('--my',((e.clientY-b.top)/b.height-.5)*2)});
/* looping assistant conversation */
const ph=hero.querySelector('.hm-phone'),box=hero.querySelector('.hm-msgs');if(!ph||!box)return;const d=ph.dataset;let vis=true,run=0;
const add=(cls,html)=>{const e=document.createElement('div');e.className='hm-m '+cls;e.innerHTML=html;box.appendChild(e);return e};
const wait=ms=>new Promise(r=>setTimeout(r,ms));
async function loop(id){while(id===run){box.classList.remove('fade');box.innerHTML='';
if(still){add('u',d.u);add('a',d.a);add('t','<i class="bi bi-patch-check-fill"></i><div><b>'+d.tt+'</b><small>'+d.ts+'</small></div>');return}
await wait(500);if(id!==run)return;add('u',d.u);await wait(900);const t=add('dots','<i></i><i></i><i></i>');await wait(1500);t.remove();add('a',d.a);await wait(1600);
add('t','<i class="bi bi-patch-check-fill"></i><div><b>'+d.tt+'</b><small>'+d.ts+'</small></div>');await wait(3800);box.classList.add('fade');await wait(600);
while(!vis&&id===run)await wait(400)}}
new IntersectionObserver(e=>{vis=e[0].isIntersecting},{threshold:.1}).observe(hero);
run++;loop(run)})();
