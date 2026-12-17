/* HOMEmind hero - realistic 3D home (Three.js r128). Scroll drives the story; no people, no toys.
   Same DOM contract as before: #s3d, canvas, .s3d-step[data-k], #s3d-hp, #s3d-bar, .s3d-hud */
(()=>{const root=document.getElementById('s3d');if(!root||!window.THREE)return;
const T=THREE,cv=root.querySelector('canvas'),steps=[...root.querySelectorAll('.s3d-step')],hp=root.querySelector('#s3d-hp'),bar=root.querySelector('#s3d-bar'),hud=root.querySelector('.s3d-hud');
const AR=(document.documentElement.lang||'en').slice(0,2)==='ar',L=(a,b)=>AR?b:a;
const R=new T.WebGLRenderer({canvas:cv,antialias:true});R.setPixelRatio(Math.min(devicePixelRatio,2));R.outputEncoding=T.sRGBEncoding;R.toneMapping=T.ACESFilmicToneMapping;R.shadowMap.enabled=true;R.shadowMap.type=T.PCFSoftShadowMap;
const S=new T.Scene,C=new T.PerspectiveCamera(38,1,.1,60);
/* ---------- helpers ---------- */
const mesh=(g,m,x,y,z,p=S,sh=true)=>{const e=new T.Mesh(g,m);e.position.set(x,y,z);e.castShadow=e.receiveShadow=sh;p.add(e);return e};
const grp=(x,y,z)=>{const g=new T.Group;g.position.set(x,y,z);S.add(g);return g};
const std=(c,r=.5,m=0,o)=>new T.MeshStandardMaterial(Object.assign({color:c,roughness:r,metalness:m},o));
const phy=(c,r,m,o)=>new T.MeshPhysicalMaterial(Object.assign({color:c,roughness:r,metalness:m},o));
const tex=(w,h,fn,rx=1,ry=1,srgb=true)=>{const c=document.createElement('canvas');c.width=w;c.height=h;fn(c.getContext('2d'),w,h);const t=new T.CanvasTexture(c);t.wrapS=t.wrapT=T.RepeatWrapping;t.repeat.set(rx,ry);t.anisotropy=8;if(srgb)t.encoding=T.sRGBEncoding;return t};
const rr=(g,x,y,w,h,r)=>{g.beginPath();g.moveTo(x+r,y);g.arcTo(x+w,y,x+w,y+h,r);g.arcTo(x+w,y+h,x,y+h,r);g.arcTo(x,y+h,x,y,r);g.arcTo(x,y,x+w,y,r);g.closePath()};
function rbox(w,h,d,r){const s=new T.Shape,x=-w/2,y=-h/2,b=Math.min(r*.4,.012);r=Math.max(r-b,.001);
s.moveTo(x+r,y);s.lineTo(x+w-r,y);s.quadraticCurveTo(x+w,y,x+w,y+r);s.lineTo(x+w,y+h-r);s.quadraticCurveTo(x+w,y+h,x+w-r,y+h);s.lineTo(x+r,y+h);s.quadraticCurveTo(x,y+h,x,y+h-r);s.lineTo(x,y+r);s.quadraticCurveTo(x,y,x+r,y);
const g=new T.ExtrudeGeometry(s,{depth:d-2*b,bevelEnabled:true,bevelThickness:b,bevelSize:b,bevelSegments:3,curveSegments:10});g.translate(0,0,-(d-2*b)/2);return g}
/* ---------- environment light (procedural studio-window HDR) ---------- */
{const pm=new T.PMREMGenerator(R),env=new T.Scene;env.add(new T.Mesh(new T.BoxGeometry(40,16,40),new T.MeshBasicMaterial({color:0x7f8e9c,side:T.BackSide})));
const lit=(w,h,x,y,z,rx,ry,k)=>{const m=new T.Mesh(new T.PlaneGeometry(w,h),new T.MeshBasicMaterial({color:new T.Color(1,.96,.9).multiplyScalar(k),side:T.DoubleSide}));m.position.set(x,y,z);m.rotation.set(rx,ry,0);env.add(m)};
lit(12,6,-18,5,0,0,Math.PI/2,7);lit(14,3,0,7.5,0,Math.PI/2,0,5);lit(10,5,4,3,18,0,0,2);S.environment=pm.fromScene(env,.03).texture;pm.dispose()}
/* ---------- textures ---------- */
const floorT=tex(1024,1024,(g,w,h)=>{const n=8,pw=w/n;for(let i=0;i<n;i++){let y=-Math.random()*h*.5;while(y<h){const len=h*(.45+Math.random()*.55);g.fillStyle=`hsl(${27+Math.random()*4},${36+Math.random()*10}%,${50+Math.random()*9}%)`;g.fillRect(i*pw,y,pw,len);for(let k=0;k<46;k++){g.strokeStyle=`rgba(70,38,16,${Math.random()*.13})`;g.lineWidth=Math.random()*1.4+.3;const x=i*pw+Math.random()*pw;g.beginPath();g.moveTo(x,y);g.lineTo(x+(Math.random()-.5)*7,y+len);g.stroke()}g.fillStyle='rgba(35,18,8,.55)';g.fillRect(i*pw,y,pw,2);y+=len}g.fillStyle='rgba(35,18,8,.55)';g.fillRect(i*pw,0,2,h)}},8,6);
const wallT=tex(512,512,(g,w,h)=>{g.fillStyle='#e9e5dd';g.fillRect(0,0,w,h);for(let i=0;i<9000;i++){g.fillStyle=`rgba(${Math.random()<.5?'255,255,255':'120,110,100'},${Math.random()*.05})`;g.fillRect(Math.random()*w,Math.random()*h,2,2)}},5,2);
const brushT=tex(256,256,(g,w,h)=>{g.fillStyle='#888';g.fillRect(0,0,w,h);for(let i=0;i<w;i++){g.fillStyle=`rgba(${Math.random()<.5?'255,255,255':'0,0,0'},${Math.random()*.16})`;g.fillRect(i,0,1,h)}},2,2,false);
const rugT=tex(256,256,(g,w,h)=>{g.fillStyle='#b7c3c0';g.fillRect(0,0,w,h);for(let i=0;i<w;i+=3){g.fillStyle=`rgba(0,0,0,${Math.random()*.06})`;g.fillRect(i,0,1,h)}g.strokeStyle='#7f918f';g.lineWidth=10;g.strokeRect(16,16,w-32,h-32)},1,1);
const blobT=tex(128,128,g=>{const r=g.createRadialGradient(64,64,6,64,64,64);r.addColorStop(0,'rgba(0,0,0,.6)');r.addColorStop(1,'rgba(0,0,0,0)');g.fillStyle=r;g.fillRect(0,0,128,128)},1,1,false);
/* ---------- room ---------- */
const floor=mesh(new T.PlaneGeometry(16,12),std(0xffffff,.5,0,{map:floorT,bumpMap:floorT,bumpScale:.35}),0,0,2.5);floor.rotation.x=-Math.PI/2;floor.castShadow=false;
const WALL=std(0xffffff,.92,0,{map:wallT,bumpMap:wallT,bumpScale:.4});
const bw=mesh(new T.PlaneGeometry(16,3),WALL,0,1.5,-2.5);bw.castShadow=false;
const lw=mesh(new T.PlaneGeometry(12,3),WALL,-5,1.5,2.5);lw.rotation.y=Math.PI/2;lw.castShadow=false;
const ceil=mesh(new T.PlaneGeometry(16,12),std(0xf5f3ee,.95),0,3,2.5);ceil.rotation.x=Math.PI/2;ceil.castShadow=false;
const WHITE=std(0xf6f6f4,.5);mesh(new T.BoxGeometry(16,.09,.025),WHITE,0,.045,-2.487);mesh(new T.BoxGeometry(.025,.09,12),WHITE,-4.987,.045,2.5);
const skyM=new T.MeshBasicMaterial({color:0x10213a,toneMapped:false});const sky=mesh(new T.PlaneGeometry(1.8,1.5),skyM,-4.985,1.6,-.6,S,false);sky.rotation.y=Math.PI/2;
[[1.92,.07,.1,0,2.35],[1.92,.07,.1,0,.85],[.07,1.58,.1,-.93,1.6],[.07,1.58,.1,.93,1.6],[.04,1.5,.08,0,1.6],[1.8,.04,.08,0,1.6]].forEach(f=>mesh(new T.BoxGeometry(f[2],f[1],f[0]),WHITE,-4.95,f[4],-.6+f[3]*0+f[3]).castShadow=false);
mesh(new T.BoxGeometry(.2,.04,2.1),WHITE,-4.9,.82,-.6,S,false);
const rug=mesh(new T.PlaneGeometry(3.2,2.1),std(0xffffff,.97,0,{map:rugT}),-.7,.006,.3,S,false);rug.rotation.x=-Math.PI/2;
const blob=(w,d,x,z)=>{const m=mesh(new T.PlaneGeometry(w,d),new T.MeshBasicMaterial({map:blobT,transparent:true,depthWrite:false}),x,.008,z,S,false);m.rotation.x=-Math.PI/2};
const art=grp(-3.9,1.65,-2.47);mesh(rbox(.7,.9,.03,.01),std(0x20262c,.5),0,0,0,art);mesh(new T.PlaneGeometry(.6,.8),new T.MeshBasicMaterial({map:tex(64,96,(g,w,h)=>{const q=g.createLinearGradient(0,0,0,h);q.addColorStop(0,'#e8dcc8');q.addColorStop(.55,'#c9d8d3');q.addColorStop(1,'#2A9D8F');g.fillStyle=q;g.fillRect(0,0,w,h);g.fillStyle='rgba(18,59,93,.8)';g.beginPath();g.arc(32,40,14,0,7);g.fill()},1,1)}),0,0,.018,art,false);
/* ---------- lights ---------- */
const hemi=new T.HemisphereLight(0xdfe9f5,0x8a7a68,.4),sun=new T.DirectionalLight(0xfff0d8,0);sun.position.set(-7,4.2,2.2);sun.target.position.set(0,.4,-1.6);S.add(sun.target);
sun.castShadow=true;sun.shadow.mapSize.set(2048,2048);sun.shadow.bias=-.0004;sun.shadow.normalBias=.02;Object.assign(sun.shadow.camera,{left:-7,right:7,top:5,bottom:-5,near:.5,far:20});
const lamp=new T.PointLight(0xffd9a8,1,12,1.6);lamp.position.set(0,2.7,.3);const glowL=new T.PointLight(0x72D1C4,0,5,2);S.add(hemi,sun,lamp,glowL);
[-2.4,0,2.4].forEach(x=>mesh(new T.CylinderGeometry(.09,.09,.01,24),new T.MeshBasicMaterial({color:0xfff4e0,toneMapped:false}),x,2.995,-.4,S,false));
/* ---------- appliances ---------- */
const STEEL=std(0xc9ced3,.3,.95,{bumpMap:brushT,bumpScale:.25}),CHROME=std(0xdfe4e8,.12,1),DARK=std(0x14181c,.3,.3);
const led=(c,x,y,z,p)=>mesh(new T.SphereGeometry(.011,12,10),new T.MeshBasicMaterial({color:c,toneMapped:false}),x,y,z,p,false);
const cyl=(r,h,m,x,y,z,p,rx)=>{const e=mesh(new T.CylinderGeometry(r,r,h,20),m,x,y,z,p);if(rx)e.rotation.x=rx;return e};
// fridge (stainless, bottom freezer)
const fridge=grp(2.95,0,-2.14);mesh(rbox(.72,1.86,.68,.025),STEEL,0,.93,0,fridge);mesh(new T.BoxGeometry(.726,.012,.686),DARK,0,.62,0,fridge);
cyl(.011,.56,CHROME,.27,1.3,.375,fridge);cyl(.011,.4,CHROME,0,.46,.375,fridge,0).rotation.z=Math.PI/2;mesh(new T.BoxGeometry(.14,.07,.01),DARK,0,1.62,.342,fridge);const fL=led(0xe5484d,0,1.62,.35,fridge);
// washer (front loader, glass door)
const washer=grp(1.7,0,-2.17);mesh(rbox(.6,.85,.6,.03),phy(0xf3f5f7,.25,.05,{clearcoat:.8,clearcoatRoughness:.2}),0,.425,0,washer);
mesh(new T.TorusGeometry(.205,.03,16,56),CHROME,0,.4,.31,washer);mesh(new T.CircleGeometry(.185,48),std(0x101316,.4),0,.4,.3,washer,false);
const drum=grp(0,.4,.304);washer.add(drum);S.remove(drum);washer.add(drum);[0,1,2].forEach(k=>{const f=mesh(new T.BoxGeometry(.035,.3,.012),std(0x59626a,.5,.7),0,0,0,drum,false);f.rotation.z=k*Math.PI/3});
mesh(new T.CircleGeometry(.185,48),phy(0xa9c2cf,.04,0,{transparent:true,opacity:.26,envMapIntensity:1.8}),0,.4,.322,washer,false);
mesh(new T.BoxGeometry(.52,.1,.01),std(0x0f1216,.15,.3),0,.77,.304,washer,false);cyl(.03,.02,CHROME,-.17,.77,.312,washer,Math.PI/2);const wL=led(0xe5484d,.14,.77,.312,washer);
const puddle=mesh(new T.CircleGeometry(.72,48),phy(0x78a9c1,.03,0,{transparent:true,opacity:.62,envMapIntensity:2.2,clearcoat:1}),1.7,.006,-1.55,S,false);puddle.rotation.x=-Math.PI/2;
const drips=[0,1,2].map(k=>mesh(new T.SphereGeometry(.013,10,8),phy(0xaad0e4,.02,0,{transparent:true,opacity:.8}),1.7+(k-1)*.13,.3,-1.86,S,false));
// split air conditioner
const ac=grp(-.3,2.2,-2.38);mesh(rbox(1.02,.3,.22,.07),phy(0xf4f6f8,.3,0,{clearcoat:.5}),0,0,0,ac);mesh(new T.BoxGeometry(.86,.035,.05),DARK,0,-.105,.1,ac,false);
const flap=mesh(new T.BoxGeometry(.84,.012,.1),std(0xeef1f3,.35),0,-.125,.1,ac,false);flap.rotation.x=.5;mesh(new T.BoxGeometry(.1,.025,.005),DARK,.36,.04,.111,ac,false);const aL=led(0xe5484d,.39,.04,.116,ac);
const cold=[...Array(14)].map(()=>mesh(new T.SphereGeometry(.05,10,8),new T.MeshBasicMaterial({color:0xcfeff2,transparent:true,opacity:0,depthWrite:false}),0,0,0,S,false));
// TV on console
const tv=grp(-2.3,0,-2.3);mesh(rbox(1.6,.42,.4,.02),std(0x6b4b34,.55),0,.21,0,tv);mesh(new T.BoxGeometry(.34,.07,.16),DARK,0,.455,.02,tv);mesh(rbox(1.3,.76,.045,.012),std(0x0b0d0f,.25,.3),0,.88+.12,.05,tv);
const scrC=document.createElement('canvas');scrC.width=512;scrC.height=290;const scrG=scrC.getContext('2d'),scrT=new T.CanvasTexture(scrC);scrT.encoding=T.sRGBEncoding;
const scr=mesh(new T.PlaneGeometry(1.24,.7),new T.MeshBasicMaterial({map:scrT,toneMapped:false}),0,1,.076,tv,false);let scrS=-1;
function drawScr(ok){if(scrS===ok)return;scrS=ok;const g=scrG;if(!ok){g.fillStyle='#0e1114';g.fillRect(0,0,512,290);g.fillStyle='#6d7780';g.font='600 22px Arial';g.textAlign='center';g.fillText(L('No signal','لا توجد إشارة'),256,150)}
else{const q=g.createLinearGradient(0,0,512,290);q.addColorStop(0,'#123B5D');q.addColorStop(1,'#2A9D8F');g.fillStyle=q;g.fillRect(0,0,512,290);g.fillStyle='#fff';g.font='700 34px Arial';g.textAlign='center';g.fillText('HOMEmind',256,150);g.font='400 18px Arial';g.fillText(L('All devices healthy','كل الأجهزة سليمة'),256,184)}scrT.needsUpdate=true}
blob(.95,.9,fridge.position.x,fridge.position.z+.05);blob(.85,.85,1.7,-2.12);blob(1.9,.8,-2.3,-2.2);
/* ---------- toolbox (the technician's arrival) ---------- */
const tbx=grp(6,0,-1.3);mesh(rbox(.46,.2,.22,.025),std(0xb3262b,.42,.55),0,.1,0,tbx);mesh(new T.BoxGeometry(.468,.008,.226),std(0x1d1f22,.6),0,.125,0,tbx,false);
mesh(new T.TorusGeometry(.1,.01,8,28,Math.PI),CHROME,0,.2,0,tbx,false);[-.14,.14].forEach(x=>mesh(new T.BoxGeometry(.04,.05,.012),CHROME,x,.12,.113,tbx,false));
/* ---------- the technician (realistic proportions, uniform, hard hat) ---------- */
const UNI=std(0x1c4668,.88),HELM=phy(0xf2f4f5,.35,0,{clearcoat:.6}),SKIN=std(0xc4906f,.62),BOOT=std(0x2b2219,.5),GLV=std(0x25292d,.7),STRIPE=std(0xdfe5e9,.45,.3),BELT=std(0x3b2b1e,.7),TEALM=std(0x2A9D8F,.55);
const part=(r1,r2,len,m,p,y)=>mesh(new T.CylinderGeometry(r1,r2,len,18),m,0,y,0,p);
const ball=(r,m,x,y,z,p,sx=1,sy=1,sz=1)=>{const e=mesh(new T.SphereGeometry(r,18,14),m,x,y,z,p);e.scale.set(sx,sy,sz);return e};
const man=grp(6,0,-1.35),hips=new T.Group;hips.position.y=.985;man.add(hips);part(.185,.17,.22,UNI,hips,0);
const torso=new T.Group;hips.add(torso);part(.2,.185,.5,UNI,torso,.34);ball(.2,UNI,0,.6,0,torso,1.35,.5,.8);part(.055,.065,.12,SKIN,torso,.73);part(.205,.205,.03,STRIPE,torso,.27);part(.19,.19,.05,BELT,torso,.08);
[-.14,.14].forEach(x=>mesh(rbox(.07,.12,.06,.015),BELT,x,.03,.15,torso));mesh(new T.BoxGeometry(.11,.05,.004),TEALM,.08,.47,.197,torso,false);
const head=new T.Group;head.position.y=.9;torso.add(head);ball(.105,SKIN,0,0,0,head,.92,1.12,1);
mesh(new T.SphereGeometry(.118,24,12,0,Math.PI*2,0,Math.PI/2),HELM,0,.035,0,head);mesh(new T.CylinderGeometry(.128,.128,.012,28),HELM,0,.032,.018,head);mesh(new T.CylinderGeometry(.119,.119,.018,28,1,true),TEALM,0,.07,0,head,false);
ball(.017,SKIN,0,-.012,.104,head,1,1.3,1.2);[-.04,.04].forEach(x=>{ball(.009,DARK,x,.02,.093,head);mesh(new T.BoxGeometry(.03,.006,.006),std(0x2a1d14,.8),x,.043,.098,head,false);ball(.025,SKIN,x*2.4,-.005,0,head,.5,1,.8)});
const arm=s=>{const sh=new T.Group;sh.position.set(s*.27,.6,0);torso.add(sh);ball(.058,UNI,0,0,0,sh);part(.052,.045,.29,UNI,sh,-.145);const el=new T.Group;el.position.y=-.29;sh.add(el);ball(.045,UNI,0,0,0,el);part(.043,.036,.26,UNI,el,-.13);const hd=new T.Group;hd.position.y=-.28;el.add(hd);ball(.046,GLV,0,-.02,0,hd,1,1.15,.9);ball(.017,GLV,0,-.02,.04,hd,.9,1.6,.9);sh.el=el;sh.hd=hd;return sh};
const armA=arm(1),armB=arm(-1);
const leg=s=>{const th=new T.Group;th.position.set(s*.095,-.02,0);hips.add(th);ball(.085,UNI,0,0,0,th);part(.085,.065,.45,UNI,th,-.225);const kn=new T.Group;kn.position.y=-.45;th.add(kn);ball(.063,UNI,0,0,0,kn);part(.062,.05,.44,UNI,kn,-.22);mesh(rbox(.1,.09,.27,.035),BOOT,0,-.47,.06,kn);th.kn=kn;return th};
const legA=leg(1),legB=leg(-1);let yaw=-Math.PI/2,wp=0,wk=0;
/* ---------- fault tags ---------- */
function lab(){const c=document.createElement('canvas');c.width=360;c.height=96;const g=c.getContext('2d'),t=new T.CanvasTexture(c);t.encoding=T.sRGBEncoding;
const s=new T.Sprite(new T.SpriteMaterial({map:t,transparent:true,depthTest:false,toneMapped:false}));s.scale.set(.95,.253,1);s.renderOrder=10;s.key='';
s.set=(txt,ok)=>{const k=txt+ok;if(s.key===k)return;s.key=k;g.clearRect(0,0,360,96);g.fillStyle='rgba(255,255,255,.97)';rr(g,6,10,348,64,32);g.fill();g.fillStyle=ok?'#2A9D8F':'#E5484D';g.beginPath();g.arc(AR?318:42,42,10,0,7);g.fill();
g.fillStyle='#123B5D';g.font='600 27px "Segoe UI",Tahoma,Arial,sans-serif';g.textBaseline='middle';g.direction=AR?'rtl':'ltr';g.textAlign=AR?'right':'left';g.fillText(txt,AR?296:66,43);t.needsUpdate=true};S.add(s);return s}
const devs=[{g:washer,x:1.7,y:1.2,f:L('Washer: not draining','الغسالة: لا تصرّف'),leds:[wL]},{g:fridge,x:2.95,y:2.18,f:L('Fridge: temp. too high','الثلاجة: حرارة مرتفعة'),leds:[fL]},{g:ac,x:-.3,y:2.6,f:L('AC: no cooling','المكيّف: لا يبرّد'),leds:[aL]},{g:tv,x:-2.3,y:1.62,f:L('TV: no signal','التلفاز: لا إشارة'),leds:[]}];
devs.forEach(d=>{d.l=lab();d.l.position.set(d.x,d.y,-1.8);d.ok=L('Fixed','تم الإصلاح')});
/* ---------- phone with the HOMEmind assistant ---------- */
const phone=grp(-1.2,1.3,1.6);mesh(rbox(.34,.7,.035,.045),std(0x2b3036,.3,.85),0,0,0,phone);
const pc=document.createElement('canvas');pc.width=300;pc.height=620;const pg=pc.getContext('2d'),ptx=new T.CanvasTexture(pc);ptx.encoding=T.sRGBEncoding;ptx.anisotropy=8;
mesh(new T.PlaneGeometry(.31,.64),new T.MeshBasicMaterial({map:ptx,toneMapped:false}),0,0,.019,phone,false);let pS=-1;
function bub(y,h,txt,me){const w=210,x=me!==AR?300-w-16:16;pg.fillStyle=me?'#2A9D8F':'#ffffff';rr(pg,x,y,w,h,18);pg.fill();pg.fillStyle=me?'#fff':'#123B5D';pg.font='500 19px "Segoe UI",Tahoma,Arial,sans-serif';pg.textBaseline='top';pg.direction=AR?'rtl':'ltr';pg.textAlign=AR?'right':'left';txt.split('\n').forEach((s,i)=>pg.fillText(s,AR?x+w-14:x+14,y+12+i*26))}
function drawPhone(s){if(pS===s)return;pS=s;const g=pg;g.fillStyle='#eef4f7';g.fillRect(0,0,300,620);g.fillStyle='#123B5D';g.fillRect(0,0,300,92);g.fillStyle='#fff';g.font='700 22px "Segoe UI",Tahoma,Arial,sans-serif';g.textBaseline='middle';g.direction='ltr';g.textAlign='center';g.fillText('HOMEmind AI',150,56);
g.textAlign=AR?'right':'left';
if(s<=1){bub(120,52,L('Washer not draining','الغسالة ما بتصرّف'),true);bub(196,84,L("Unplug it first.\nLet's check safely.",'افصل الكهربا أول.\nوبعدين بنفحص بأمان.'),false)}
else if(s===2){bub(120,52,L('Checking 4 devices','فحص 4 أجهزة'),false);devs.forEach((d,i)=>{g.fillStyle='#fff';rr(g,16,190+i*62,268,50,14);g.fill();g.fillStyle='#E5484D';g.beginPath();g.arc(AR?262:40,215+i*62,8,0,7);g.fill();g.fillStyle='#123B5D';g.font='500 18px "Segoe UI",Tahoma,Arial,sans-serif';g.direction=AR?'rtl':'ltr';g.textAlign=AR?'right':'left';g.fillText(d.f,AR?244:58,216+i*62)})}
else if(s===3){bub(120,52,L('Recommended technician','الفني المقترح'),false);g.fillStyle='#fff';rr(g,16,196,268,150,18);g.fill();g.fillStyle='#123B5D';g.font='700 21px "Segoe UI",Tahoma,Arial,sans-serif';g.direction=AR?'rtl':'ltr';g.textAlign=AR?'right':'left';g.fillText(L('Certified technician','فني معتمد'),AR?268:32,232);g.font='500 18px "Segoe UI",Tahoma,Arial,sans-serif';g.fillStyle='#64748B';g.fillText(L('4.9 rating - 12 min away','تقييم 4.9 - على بعد 12 د'),AR?268:32,268);g.fillStyle='#2A9D8F';rr(g,32,292,236,40,12);g.fill();g.fillStyle='#fff';g.textAlign='center';g.fillText(L('Send request','أرسل الطلب'),150,313)}
else if(s===4){bub(120,52,L('Repair in progress','الصيانة قيد التنفيذ'),false);g.fillStyle='#dfe9ee';rr(g,24,200,252,14,7);g.fill();g.fillStyle='#2A9D8F';rr(g,24,200,160,14,7);g.fill()}
else{bub(120,84,L('All devices fixed.\nSaved to your history.','تم إصلاح كل الأجهزة.\nوتم حفظها بسجلّك.'),false);g.fillStyle='#2A9D8F';g.beginPath();g.arc(150,300,34,0,7);g.fill();g.strokeStyle='#fff';g.lineWidth=7;g.lineCap='round';g.beginPath();g.moveTo(134,300);g.lineTo(146,313);g.lineTo(168,288);g.stroke()}
ptx.needsUpdate=true}
/* ---------- scan beam ---------- */
const beam=mesh(new T.PlaneGeometry(.06,2.9),new T.MeshBasicMaterial({color:0x72D1C4,transparent:true,opacity:.55,blending:T.AdditiveBlending,depthWrite:false,toneMapped:false}),0,1.45,-1.7,S,false);
/* ---------- camera chapters: pos xyz, target xyz ---------- */
const cams=[[.4,1.75,6.4,.2,1.2,-1.6],[-1.5,1.5,3.8,-.9,1.25,-.2],[.3,1.8,5.4,.3,1.3,-1.8],[-.8,1.5,3.9,1.7,.95,-1.8],[2.1,1.45,3.7,2.1,1,-2],[.2,1.75,6.5,.2,1.2,-1.6]];
const cl=T.MathUtils.clamp,lp=T.MathUtils.lerp,sm=(a,b,x)=>T.MathUtils.smoothstep(x,a,b),look=new T.Vector3,nightC=new T.Color(0x0b1626),dayC=new T.Color(0xe9eef2),skyN=new T.Color(0x10213a),skyD=new T.Color(0xcfe7f7),tmp=new T.Color;
const still=matchMedia('(prefers-reduced-motion: reduce)').matches;let p=0,W=0,H=0;
function frame(ms){requestAnimationFrame(frame);const r=root.getBoundingClientRect();if(r.bottom<0||r.top>innerHeight)return;hud.style.display=r.bottom<innerHeight?'none':'';const t=still?0:ms/1000;
const mid=innerHeight/2,c=steps.map(e=>{const q=e.getBoundingClientRect();return q.top+Math.min(q.height,innerHeight)/2});
let n=0;while(n<steps.length-1&&c[n+1]<mid)n++;const nx=Math.min(n+1,steps.length-1),fr=nx>n?cl((mid-c[n])/(c[nx]-c[n]),0,1):0,goal=lp(+steps[n].dataset.k,+steps[nx].dataset.k,fr);p=lp(p,goal,.08);
if(cv.clientWidth!==W||cv.clientHeight!==H){W=cv.clientWidth;H=cv.clientHeight;R.setSize(W,H,false);C.aspect=W/H;const wide=W>900,rtl=document.documentElement.dir==='rtl';C.fov=wide?38:60;C.setViewOffset(W,H,wide?(rtl?1:-1)*W*.17:0,wide?-H*.05:H*.16,W,H)}
const i=Math.min(4,Math.floor(p)),f=sm(0,1,p-i),a=cams[i],b=cams[i+1],v=k=>lp(a[k],b[k],f);
C.position.set(v(0)+Math.sin(t*.25)*.06,v(1)+Math.sin(t*.2)*.02,v(2));C.lookAt(look.set(v(3),v(4),v(5)));
const day=sm(3.2,4.8,p),fixed=k=>p>3.55+k*.27;let fx=0;
devs.forEach((d,k)=>{const ok=fixed(k);fx+=ok;d.leds.forEach(l=>l.material.color.set(ok?0x35d6b8:0xe5484d).multiplyScalar(ok?1:.6+.4*Math.sin(t*6+k)));d.l.set(ok?d.ok:d.f,ok);
const sx=lp(-3.6,3.6,cl((p-1.4)/1.2,0,1));d.l.visible=p>1.4&&(sx>d.x-.15||p>2.6)&&p<5.2;d.l.position.y=d.y+Math.sin(t*1.6+k)*.02;if(!ok&&p<3.55)d.g.rotation.z=Math.sin(t*34+k)*.0025;else d.g.rotation.z=0});
drawScr(fixed(3)?1:0);
puddle.scale.setScalar(Math.max(.001,1-sm(3.6,4.3,p)));puddle.visible=puddle.scale.x>.01;drips.forEach((d,k)=>{d.visible=!fixed(0);d.position.y=.32-((t*.9+k*.33)%1)*.32});
drum.rotation.z=fixed(0)?t*5:0;
const acOn=fixed(2);flap.rotation.x=acOn?.9:.5;cold.forEach((q,k)=>{const u=(t*.45+k/14)%1;q.material.opacity=acOn?.16*(1-u)*sm(3.9,4.4,p):0;q.position.set(-.3+Math.sin(k*2.1)*.35,2.05-u*1.5,-2.15+u*.9);q.scale.setScalar(.6+u*1.8)});
// phone
const ps=p<.6?0:p<1.4?1:p<2.6?2:p<3.4?3:p<4.5?4:5;drawPhone(ps);const pin=sm(.4,.9,p),pfar=sm(1.6,2.4,p);phone.visible=pin>0;phone.scale.setScalar(Math.max(.01,pin)*lp(1,1.35,pfar));
phone.position.set(lp(-1.2,-2.55,pfar),lp(1.25,1.15,pfar)+Math.sin(t*1.4)*.015,lp(1.6,.55,pfar));phone.rotation.set(-.06,lp(.28,.45,pfar)+Math.sin(t*.7)*.04,0);
glowL.intensity=phone.visible?.7*(1-day):0;glowL.position.set(phone.position.x,phone.position.y,phone.position.z+.5);
// scan beam
const scanning=p>1.4&&p<2.6;beam.visible=scanning;beam.position.x=lp(-3.6,3.6,cl((p-1.4)/1.2,0,1));beam.material.opacity=.45+Math.sin(t*10)*.1;
// technician: walks in with the toolbox, repairs the washer, then the fridge, then gives a thumbs-up
const come=sm(2.4,3.2,p),toF=sm(3.7,3.95,p),back=sm(4.5,4.95,p);man.visible=come>0;
man.position.set(p<3.7?lp(6,1.5,come):p<4.5?lp(1.5,2.7,toF):lp(2.7,.5,back),0,p<4.5?-1.35:lp(-1.35,.1,back));
const walk=(come>0&&come<1)||(toF>0&&toF<1)||(back>0&&back<1),yt=p<3.2?-Math.PI/2:p<3.7?Math.PI+.45:p<4.0?Math.PI/2:p<4.5?Math.PI-.3:p<4.85?-1:0;
let dy=((yt-yaw+Math.PI)%(2*Math.PI)+2*Math.PI)%(2*Math.PI)-Math.PI;yaw+=dy*.12;man.rotation.y=yaw;wk=lp(wk,walk?1:0,.15);if(!still&&walk)wp+=.11;
const sw=Math.sin(wp)*wk,cw=Math.cos(wp)*wk,cr=sm(3.2,3.35,p)*(1-sm(3.62,3.74,p)),wr=Math.max(cr,sm(4.0,4.1,p)*(1-sm(4.4,4.5,p))),jit=still?0:Math.sin(t*9)*.18*wr,th=sm(4.85,5,p);
legA.rotation.x=lp(-sw*.55,-1.25,cr);legB.rotation.x=lp(sw*.55,-1.1,cr);legA.kn.rotation.x=lp(.7*Math.max(0,cw),1.45,cr);legB.kn.rotation.x=lp(.7*Math.max(0,-cw),1.35,cr);
hips.position.y=lp(.985,.67,cr)+Math.abs(sw)*.015;torso.rotation.x=.4*cr+.05*wk;head.rotation.x=-.1*cr;
const carry=p<3.25;armA.rotation.x=lp(sw*.45,-1.15,wr);armA.el.rotation.x=lp(-.15,-.55,wr)+jit;
armB.rotation.x=carry?.04:lp(lp(-sw*.45,-1.2,wr),-.4,th);armB.rotation.z=-.35*th;armB.el.rotation.x=carry?-.25:lp(lp(-.15,-.5,wr)-jit,-1.9,th);
if(carry!==tbx.carry){tbx.carry=carry;if(carry){armB.hd.add(tbx);tbx.position.set(0,-.5,0);tbx.rotation.set(0,Math.PI/2,0)}else{S.attach(tbx);tbx.position.set(1.0,0,-1.25);tbx.rotation.set(0,.3,0)}}
// light mood: dim evening -> daylight through the window
hemi.intensity=lp(.28,.62,day);sun.intensity=day*2.6;lamp.intensity=lp(1.25,.45,day);R.toneMappingExposure=lp(.82,1.02,day);
skyM.color.copy(skyN).lerp(skyD,sm(3,4.8,p));S.background=tmp.copy(nightC).lerp(dayC,day);
const pct=20+fx*20;hp.textContent=pct+'%';bar.style.width=pct+'%';bar.style.background=pct<60?'#e5484d':'#2A9D8F';
steps.forEach((s,k)=>s.classList.toggle('on',k===(fr<.5?n:nx)));R.render(S,C)}
requestAnimationFrame(frame)})();
