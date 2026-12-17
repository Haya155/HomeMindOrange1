(()=>{const $=s=>[...document.querySelectorAll(s)],calm=matchMedia('(prefers-reduced-motion: reduce)').matches;
document.documentElement.classList.add('js-hv');
const io=new IntersectionObserver(es=>es.forEach(e=>{if(e.isIntersecting){e.target.classList.add('seen');io.unobserve(e.target)}}),{threshold:.15});$('.hv').forEach(e=>io.observe(e));
// real photos and screenshots replace placeholders once the files exist
$('img[data-photo]').forEach(i=>{const n=new Image;n.onload=()=>i.src=n.src;n.src=i.dataset.photo});
$('img[data-shot]').forEach(i=>{i.onload=()=>{i.parentElement.hidden=false;const s=i.closest('.hv-showcase');if(s)s.hidden=false};i.src=i.dataset.shot});
const w=$('.hv-rotor span');let n=0;if(!calm&&w.length)setInterval(()=>{w.forEach(e=>e.classList.remove('out'));w[n].classList.replace('on','out');n=(n+1)%w.length;w[n].classList.add('on')},2800);
const list=document.querySelector('.hv-steps'),bg=document.querySelector('.hv-cine .bg'),links=$('.home-navbar .nav-link[href^="#"]');
function scroll(){const h=innerHeight,r=list.getBoundingClientRect(),p=calm?1:Math.min(1,Math.max(0,(h*.85-r.top)/(h*.55)));list.style.setProperty('--p',p);[...list.children].forEach((li,k)=>li.classList.toggle('on',p>k/4));
if(!calm){const c=bg.parentElement.getBoundingClientRect();bg.style.transform=`translateY(${(c.top+c.height/2-h/2)*-.08}px)`}
let cur=links[0];links.forEach(a=>{const t=document.querySelector(a.getAttribute('href'));if(t&&t.getBoundingClientRect().top<h*.4)cur=a});links.forEach(a=>a.classList.toggle('active',a===cur))}
addEventListener('scroll',scroll,{passive:true});scroll()})();
