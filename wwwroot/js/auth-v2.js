(()=>{const st=document.querySelector('.auth-stage');if(!st)return;
const cap=st.querySelector('.stage-cap'),dots=st.querySelector('.stage-dots'),signup=document.querySelector('.signup-view');
const S={login:['The AC dies. He has no idea how to fix it.','He opens HOMEmind.','He describes the problem to the AI.','A technician is on the way.','Fixed. Back to comfort.'],
signup:['Your account is the key to your home.','Turn the key.','Your devices wake up.','Welcome home. Meet Mindo.']};
const calm=matchMedia('(prefers-reduced-motion: reduce)').matches;let mode='login',i=0,t;
const svg=()=>st.querySelector('.stage-'+mode);
function show(k){i=k;const n=S[mode].length;svg().querySelectorAll('[data-on]').forEach(e=>e.classList.toggle('on',e.dataset.on.split(',').includes(String(k+1))));
svg().style.setProperty('--w',(k+1)/n);cap.textContent=S[mode][k];dots.innerHTML=S[mode].map((_,j)=>`<i class="${j===k?'on':''}"></i>`).join('');
clearTimeout(t);if(!calm)t=setTimeout(()=>show((k+1)%n),k===n-1?4200:3300)}
function setMode(m){if(m===mode)return;mode=m;st.dataset.mode=m;show(calm?S[m].length-1:0)}
if(signup)new MutationObserver(()=>setMode(signup.classList.contains('active-view')?'signup':'login')).observe(signup,{attributes:true,attributeFilter:['class']});
mode=signup&&signup.classList.contains('active-view')?'signup':'login';st.dataset.mode=mode;show(calm?S[mode].length-1:0)})();
