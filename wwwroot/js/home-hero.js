(() => {
const root = document.getElementById("hm3"), view = document.getElementById("view"),
      world = document.getElementById("world"), wand = document.getElementById("wand"),
      canvas = document.getElementById("fx"), ctx = canvas.getContext("2d"),
      img = world.querySelector("img");
const $ = id => root.querySelector("#" + id);
const still = matchMedia("(prefers-reduced-motion: reduce)").matches;

// box = [x, y, width, height] in image pixels, room = scroll stage
const items = [
  { id:"washer", room:1, box:[455,424,115,152], en:"Washing machine", ar:"الغسالة" },
  { id:"dryer",  room:1, box:[573,424,99,150],  en:"Dryer", ar:"النشافة" },
  { id:"fridge", room:2, box:[222,706,141,287], en:"Refrigerator", ar:"الثلاجة" },
  { id:"hood",   room:2, box:[526,645,137,108], en:"Extractor hood", ar:"الشفاط" },
  { id:"stove",  room:2, box:[555,836,110,30],  en:"Stove", ar:"الغاز" },
  { id:"oven",   room:2, box:[555,867,110,106], en:"Oven", ar:"الفرن" },
  { id:"ac",     room:3, box:[923,286,168,60],  en:"Air conditioner", ar:"المكيف" },
  { id:"tv",     room:4, box:[851,707,198,123], en:"Television", ar:"التلفزيون" }
];
// camera target for each stage
// overview, laundry, kitchen, bedroom, living room, overview
const shots = [[0,0,1448,1086],[212,224,550,386],[172,620,610,412],[771,232,579,378],[799,620,549,412],[0,0,1448,1086]];

const focus = document.createElement("div");
focus.className = "hm3-focus";
world.appendChild(focus);

// one snap point and one dot for each stage
const scrollToStage = n => scrollTo({ top: root.offsetTop + n*innerHeight, behavior: still ? "auto" : "smooth" });
const dots = shots.map((_, n) => {
  root.insertAdjacentHTML("beforeend", `<i class="hm3-step" style="top:${n*100}vh"></i>`);
  const d = document.createElement("button");
  d.type = "button"; d.setAttribute("aria-label", "Stage " + (n+1));
  d.onclick = () => scrollToStage(n);
  $("dots").appendChild(d);
  return d;
});
const snap = () => document.documentElement.classList.toggle("hm3-snap", root.getBoundingClientRect().bottom >= innerHeight - 2);
addEventListener("scroll", snap, { passive:true });
snap();

const text = {
  en:{ health:"Home health", instruction:"Scroll to explore. Click a device to restore it.", demo:"Interactive demonstration · not a live diagnosis", rooms:[
      ["Every device.\nBetter care.","Manage your appliances, understand faults with AI, and find the right maintenance support."],
      ["Laundry room","A leaking washer. A shaking dryer. Explore the repair demonstration, and keep real device details, warranties, and service records together with HOMEmind."],
      ["Kitchen","From cooling to cooking, every appliance has a role. Try the interactive repairs, then discover an easier way to describe faults and request maintenance support."],
      ["Bedroom","Comfort starts with a well-cared-for home. Restore the air conditioner in this demonstration, and keep warranty and maintenance details ready for your next service."],
      ["Living room","Bring movie night back to life in this demonstration. With AI guidance and repair history in one place, HOMEmind helps you understand your next maintenance step."],
      ["Your home.\nBetter connected.","Organize appliances, follow maintenance, and find professional support when you need it."]], ok:"Restored", count:"restored in this demonstration", stages:["Home overview","Laundry room","Kitchen","Bedroom","Living room","Home summary"] },
  ar:{ health:"صحة المنزل", instruction:"مرّر لاستكشاف المنزل، واضغط على الأجهزة لتجربة إصلاحها.", demo:"عرض تفاعلي توضيحي · ليس تشخيصاً فعلياً", rooms:[
      ["أجهزتك.\nعناية أفضل.","أدر أجهزتك، وافهم أعطالها بالذكاء الاصطناعي، واعثر على المساعدة المناسبة."],
      ["غرفة الغسيل","غسالة تسرّب الماء ونشافة تهتز. جرّب الإصلاح في هذا العرض التوضيحي، واجمع تفاصيل أجهزتك الفعلية وكفالاتها وسجلات صيانتها مع HOMEmind."],
      ["المطبخ","من التبريد إلى الطهي، لكل جهاز دوره. جرّب إصلاح الأجهزة تفاعلياً، واكتشف طريقة أسهل لوصف الأعطال وطلب المساعدة المناسبة للصيانة."],
      ["غرفة النوم","الراحة تبدأ بالعناية بالمنزل. جرّب إصلاح المكيف في هذا العرض التوضيحي، واحتفظ بتفاصيل الكفالة وسجل الصيانة لتكون جاهزة عند طلب الخدمة."],
      ["غرفة المعيشة","أعد الحياة لسهرة الفيلم في هذا العرض التوضيحي. يجمع HOMEmind إرشادات الذكاء الاصطناعي وسجل الإصلاحات لمساعدتك على فهم خطوتك التالية في الصيانة."],
      ["منزلك.\nعناية متكاملة.","رتّب أجهزتك، وتابع الصيانة، واعثر على المساعدة المهنية وقت الحاجة."]], ok:"تم الإصلاح", count:"تم إصلاحها في هذا العرض", stages:["نظرة على المنزل","غرفة الغسيل","المطبخ","غرفة النوم","غرفة المعيشة","ملخص المنزل"] }
};
let lang = root.lang === "ar" ? "ar" : "en", stage = -1, visible = true;

items.forEach(it => {
  it.state = "broken"; it.start = 0;
  const b = it.el = document.createElement("button");
  const [x,y,w,h] = it.box;
  b.type = "button"; b.className = "hm3-spot";
  Object.assign(b.style, { left:x/14.48+"%", top:y/10.86+"%", width:w/14.48+"%", height:h/10.86+"%" });
  b.onclick = () => repair(it);
  b.onpointerenter = () => wand.classList.toggle("hot", it.state === "broken");
  b.onpointerleave = () => wand.classList.remove("hot");
  world.appendChild(b);
});

function repair(it) {
  if (it.state !== "broken") return;   // no overlap, never breaks again
  it.state = "repairing"; it.start = performance.now();
  it.puffs = makeCloud(it.box);
  it.el.classList.add("repairing");
  wand.classList.remove("cast"); void wand.getBoundingClientRect(); wand.classList.add("cast");
  setTimeout(() => { it.state = "restored"; it.el.classList.replace("repairing","restored"); labels(); }, still ? 50 : REPAIR*1000);
}

function labels() {
  const t = text[lang], s = Math.max(stage,0), done = items.filter(i => i.state === "restored").length;
  $("title").replaceChildren(...t.rooms[s][0].split("\n").map((line, index) => {
    const span = document.createElement("span");
    span.textContent = line;
    if (index) span.className = "hm3-accent";
    return span;
  }));
  $("sub").textContent = s === 5 ? `${t.rooms[s][1]} — ${done} / ${items.length} ${t.count}` : t.rooms[s][1];
  $("hm3-instruction").textContent = t.instruction;
  $("hm3-demo").textContent = t.demo;
  $("dots").setAttribute("aria-label", lang === "ar" ? "غرف المنزل" : "House rooms");
  dots.forEach((dot, index) => {
    dot.setAttribute("aria-label", t.stages[index]);
    dot.setAttribute("aria-current", String(index === s));
  });
  items.forEach(i => i.el.setAttribute("aria-label", `${i[lang]}: ${i.state === "restored" ? t.ok : lang === "en" ? "faulty, activate to restore" : "معطل، اضغط للإصلاح"}`));
  root.classList.add("night");   // dark background, so the room light stands out
  const health = Math.round(done / items.length * 100);
  $("healthName").textContent = t.health;
  $("healthValue").textContent = health + "%";
  $("healthBar").style.width = health + "%";
  $("hm3-progress").setAttribute("aria-valuenow", String(health));
  $("hm3-progress").setAttribute("aria-label", t.health);
}

// wand: only over the scene, only for a mouse
root.addEventListener("pointermove", e => {
  const on = e.pointerType === "mouse" && !!e.target.closest(".hm3-view");
  root.classList.toggle("wanded", on);
  wand.classList.toggle("on", on);
  wand.style.transform = `translate(${e.clientX-5}px,${e.clientY-5}px)`;
  mouse.x = e.clientX / innerWidth - .5; mouse.y = e.clientY / innerHeight - .5;
});
const hideWand = () => wand.classList.remove("on");
root.addEventListener("pointerleave", hideWand);
addEventListener("scroll", () => { if (root.getBoundingClientRect().bottom < innerHeight) hideWand(); }, { passive:true });
const mouse = { x:0, y:0 };

// camera flight from one stage to the next
const FLIGHT = 1500;
let from = shots[0], cam = shots[0], to = 0, began = 0, fromFocus = 0, focusNow = 0;

function camera() {
  const max = root.offsetHeight - innerHeight;
  const s = Math.round(Math.min(Math.max(-root.getBoundingClientRect().top / max, 0), 1) * 5);
  if (s !== to) { from = cam; to = s; began = performance.now(); fromFocus = focusNow; }

  const p = still ? 1 : Math.min((performance.now() - began) / FLIGHT, 1);
  const e = p < .5 ? 4*p*p*p : 1 - Math.pow(-2*p+2, 3)/2;     // slow, fast, slow
  const arc = Math.sin(Math.PI*e);
  cam = from.map((v,n) => v + (shots[to][n]-v)*e);

  const inRoom = to > 0 && to < 5;
  // between two rooms the camera pulls back, so we see it travel
  const back = inRoom && fromFocus > .5 ? 1 + arc*.45 : 1;
  const x = cam[0] - cam[2]*(back-1)/2, y = cam[1] - cam[3]*(back-1)/2, w = cam[2]*back, h = cam[3]*back;
  focusNow = (fromFocus + ((inRoom ? 1 : 0) - fromFocus)*e) * (1 - arc*.8);

  const W = view.clientWidth, H = view.clientHeight;
  view.style.filter = arc > .05 && !still ? `blur(${(arc*arc*1.6).toFixed(2)}px)` : "none";
  root.classList.toggle("moving", p < .75);
  arrived = p > .6;

  // small cinematic push-in while a device is being repaired
  const punch = Math.max(0, ...items.map(it => it.state === "repairing" && !still ? Math.sin(Math.PI*Math.min((performance.now()-it.start)/1000/REPAIR, 1)) : 0));
  const k = Math.min(W/w, H/h) * (1 + punch*.06);
  const px = still ? 0 : mouse.x*-6, py = still ? 0 : mouse.y*-4;
  world.style.transform = `translate(${W/2-(x+w/2)*k+px}px,${H/2-(y+h/2)*k+py}px) scale(${k})`;
  Object.assign(focus.style, { left:x+"px", top:y+"px", width:w+"px", height:h+"px" });
  focus.style.opacity = focusNow;

  if (s !== stage) {
    stage = s;
    dots.forEach((d,n) => d.classList.toggle("on", n === s));
    items.forEach(it => it.el.tabIndex = s === 0 || s === 5 || it.room === s ? 0 : -1);
    labels();
  }
}

// ---------- smoke and cloud ----------
const REPAIR = 1.7;   // seconds
function sprite(rgb) {
  const c = document.createElement("canvas"); c.width = c.height = 128;
  const g = c.getContext("2d"), f = g.createRadialGradient(64,64,0,64,64,64);
  f.addColorStop(0, `rgba(${rgb},1)`); f.addColorStop(.55, `rgba(${rgb},.9)`); f.addColorStop(1, `rgba(${rgb},0)`);
  g.fillStyle = f; g.fillRect(0,0,128,128);
  return c;
}
const white = sprite("255,255,255"), shade = sprite("165,200,210"), smoke = sprite("75,80,90"), dark = sprite("10,18,30");
function puff(image, x, y, r, alpha) {
  ctx.globalAlpha = Math.max(0, Math.min(alpha, 1));
  ctx.drawImage(image, x-r, y-r, r*2, r*2);
  ctx.globalAlpha = 1;
}

// the broken look: dim appliance and rising smoke
function damage(it, t) {
  const [x,y,w,h] = it.box, cx = x+w/2, size = Math.max(w, 80);
  ctx.save(); ctx.translate(cx, y+h/2); ctx.scale(w*.75, Math.max(h,50)*.75);
  puff(dark, 0, 0, 1, .42); ctx.restore();
  const cold = it.id === "fridge";
  for (let i = 0; i < 9; i++) {
    const d = (t/2600 + i/9) % 1;
    puff(cold ? white : smoke, cx + Math.sin(t/700+i*2)*w*.18 + (i%3-1)*w*.2,
         y + h*.3 - d*95, size*(.16+d*.3), (1-d)*(cold ? .4 : .9));
  }
}

function makeCloud([x,y,w,h]) {
  const bw = Math.max(w, 90), bh = Math.max(h, 70), s = Math.max(bw, bh), list = [];
  for (let i = 0; i < 16; i++)     // solid middle
    list.push({ x:(i%4/3-.5)*bw*.85, y:(Math.floor(i/4)/3-.5)*bh*.85, r:s*.27 });
  for (let i = 0; i < 18; i++) {   // round edges
    const a = i/18*Math.PI*2;
    list.push({ x:Math.cos(a)*bw*.6, y:Math.sin(a)*bh*.6, r:s*(.17+Math.random()*.1) });
  }
  return list;
}

function cloud(it, age) {
  const [x,y,w,h] = it.box, cx = x+w/2, cy = y+h/2;
  const grow = 1 - Math.pow(1 - Math.min(age/.45, 1), 3);
  const fade = Math.max(0, (age-.85) / (REPAIR-.85));
  const spread = grow * (1 + fade*1.1);
  // each ball has its own shadow, so the cloud looks full of volume
  it.puffs.forEach((p,i) => {
    const px = cx + p.x*spread, py = cy + p.y*spread - fade*35 + Math.sin(age*6+i)*3;
    const r = p.r * (.35 + .65*grow) * (1 - fade*.25);
    puff(shade, px+3, py+r*.16, r*1.03, 1-fade);
    puff(white, px-2, py-r*.08, r*.9, 1-fade);
  });
}

// stars and a light ring when the device comes back
function shine(it, age) {
  const [x,y,w,h] = it.box, d = (age-.9) / 1.4;
  if (d < 0 || d > 1 || still) return;
  const cx = x+w/2, cy = y+h/2, R = Math.max(w,h)*(.4+d*.6);
  ctx.globalAlpha = 1-d;
  ctx.strokeStyle = "#72D1C4"; ctx.lineWidth = 3*(1-d)+1;
  ctx.beginPath(); ctx.ellipse(cx, cy, R, R*.8, 0, 0, 7); ctx.stroke();
  for (let i = 0; i < 9; i++) {
    const a = i*2.4, sx = cx+Math.cos(a)*R*.85, sy = cy+Math.sin(a)*R*.7, r = (5+i%3*3)*Math.sin(Math.PI*d);
    line("#ffffff", 2.5, sx-r, sy, sx+r, sy); line("#ffffff", 2.5, sx, sy-r, sx, sy+r);
  }
  ctx.globalAlpha = 1;
}

function line(color, width, ...p) {
  ctx.strokeStyle = color; ctx.lineWidth = width; ctx.beginPath(); ctx.moveTo(p[0], p[1]);
  for (let i = 2; i < p.length; i += 2) ctx.lineTo(p[i], p[i+1]);
  ctx.stroke();
}
function oval(color, x, y, rx, ry) { ctx.fillStyle = color; ctx.beginPath(); ctx.ellipse(x,y,rx,ry,0,0,7); ctx.fill(); }
function airflow(x, y, w, t, rough) {
  for (let i = 0; i < 3; i++) {
    const d = (t/30 + i*18) % 55, wob = rough ? Math.sin(t/90+i*3)*8 : 0;
    line(`rgba(114,209,196,${.8 - d/70})`, 2, x+i*w/3, y+d, x+i*w/3+w/6+wob, y+d+7, x+i*w/3+w/3, y+d);
  }
}
function drops(x, y, fall, t) {
  for (let i = 0; i < 3; i++) {
    const d = (t/1100 + i/3) % 1;
    oval(`rgba(70,160,215,${1-d*.6})`, x+i*9, y+d*d*fall, 2.5, 4.5);
  }
}
function puddle(x, y, rx, k, t) {
  oval(`rgba(75,155,205,${.45*k})`, x, y, rx*(.4+.6*k), 9*k);
  oval(`rgba(255,255,255,${.6*k})`, x-rx*.25+Math.sin(t/900)*4, y-2, rx*.25*k, 2*k);
}

const effects = {
  washer(k,t,[x,y,w,h]) { shake([x,y,w,h], k, t); puddle(x+w/2, y+h+4, 105, k, t); if (k) { ctx.globalAlpha = k; drops(x+30, y+h-30, 34, t); drops(x+65, y+h-30, 34, t+400); } },
  dryer(k,t,b) {
    shake(b, k, t*1.4);
    for (let i = 0; i < 9; i++) { const d = (t/1800 + i/9) % 1; oval(`rgba(125,115,105,${(1-d)*k})`, b[0]+i*12+Math.sin(t/300+i)*5, b[1]+20-d*45, 2, 2); }
  },
  fridge(k,t,[x,y,w,h]) {
    puddle(x+w/2, y+h+5, 115, k, t);
    const lit = Math.sin(t/260) + Math.sin(t/610) > .4 ? .7 : .1;
    line(`rgba(255,214,130,${k ? lit*k : 0})`, 5, x+w/2+1, y+25, x+w/2+1, y+170);
  },
  hood(k,t,[x,y,w,h]) {
    const dim = (.25 + .2*Math.sin(t/240)) * k;
    ctx.fillStyle = `rgba(20,30,45,${dim})`;
    ctx.beginPath(); ctx.moveTo(x+25,y+h-4); ctx.lineTo(x+w-25,y+h-4); ctx.lineTo(x+w,y+h+55); ctx.lineTo(x,y+h+55); ctx.fill();
    airflow(x+25, y+h, w-50, k ? t : t*.6, k > .5);
  },
  stove(k,t,[x,y,w]) {
    if (!k || t % 1100 > 350) return;
    for (let i = 0; i < 6; i++) { const a = Math.PI*(1+i/5), r = 18+i%2*12; line(`rgba(255,184,60,${k})`, 2, x+28, y+8, x+28+Math.cos(a)*r, y+8+Math.sin(a)*r); }
  },
  oven(k,t,[x,y,w]) {
    ctx.fillStyle = "#07131f"; ctx.fillRect(x+38, y-11, 36, 11);
    ctx.font = "bold 10px sans-serif"; ctx.textAlign = "center";
    ctx.fillStyle = k > .3 ? "#ffab40" : "#72D1C4";
    if (k < .3 || t % 1400 < 900) ctx.fillText(k > .3 ? "E-03" : "180°", x+56, y-2);
  },
  ac(k,t,[x,y,w,h]) {
    if (k) { ctx.globalAlpha = k; drops(x+45, y+h-4, 85, t); drops(x+110, y+h-4, 70, t+500); ctx.globalAlpha = 1; }
    airflow(x+20, y+h-6, w-40, t, k > .5);
  },
  tv(k,t,[x,y,w,h]) {
    const on = 1 - k;
    if (on) {
      ctx.globalAlpha = on;
      const g = ctx.createLinearGradient(x, y, x+w, y+h); g.addColorStop(0,"#123B5D"); g.addColorStop(1,"#2A9D8F");
      ctx.fillStyle = g; ctx.fillRect(x+3, y+3, w-6, h-6);
      ctx.fillStyle = "#fff"; ctx.font = "bold 24px sans-serif"; ctx.textAlign = "center"; ctx.fillText("HOMEmind", x+w/2, y+h/2+8);
      ctx.globalAlpha = 1;
    }
    for (let i = 0; i < 4; i++) {
      const gy = y+6 + ((Math.floor(t/350)*37 + i*29) % (h-14));
      ctx.fillStyle = `rgba(${i%2 ? "114,209,196" : "180,190,205"},${.4*k})`;
      ctx.fillRect(x+4+i*11, gy, w-55, 2+i%3);
    }
  }
};
// vibrate only the appliance pixels
function shake([x,y,w,h], k, t) {
  if (!k || still) return;
  ctx.drawImage(img, x,y,w,h, x+Math.sin(t/28)*4*k, y+Math.cos(t/41)*1.8*k, w,h);
}

// ---------- room lighting ----------
const layer = () => Object.assign(document.createElement("canvas"), { width:1448, height:1086 });
const darkness = layer(), lit = layer(), lc = lit.getContext("2d");
const level = [.2,.2,.2,.2];          // 0 = dark, 1 = fully lit
let arrived = true;
function paintDarkness() {            // a dark copy in the shape of the house
  const d = darkness.getContext("2d");
  d.drawImage(img,0,0); d.globalCompositeOperation = "source-in";
  d.fillStyle = "#061527"; d.fillRect(0,0,1448,1086);
}
img.complete ? paintDarkness() : img.addEventListener("load", paintDarkness);

function lighting() {
  lc.globalCompositeOperation = "source-over";
  lc.clearRect(0,0,1448,1086); lc.drawImage(darkness,0,0);
  lc.globalCompositeOperation = "destination-out";
  level.forEach((v, r) => {
    const own = items.filter(it => it.room === r+1);
    const fixed = own.filter(it => it.state === "restored").length / own.length;
    let goal = .2;                                      // dim house
    if (arrived && stage === r+1) goal = 1;             // the room we entered
    if (stage === 5) goal = .3 + .7*fixed;              // repaired rooms shine
    level[r] += (goal - level[r]) * (still ? 1 : .04);  // soft fade
    lc.fillStyle = `rgba(0,0,0,${level[r]})`;
    lc.fillRect(...shots[r+1]);
  });
  ctx.globalAlpha = .42; ctx.drawImage(lit,0,0); ctx.globalAlpha = 1;

  ctx.globalCompositeOperation = "lighter";             // warm ceiling glow
  level.forEach((v, r) => {
    const [x,y,w,h] = shots[r+1], glow = ctx.createRadialGradient(x+w/2,y,0,x+w/2,y,w*.6);
    glow.addColorStop(0, `rgba(255,190,110,${Math.max(v-.2,0)*.22})`);
    glow.addColorStop(1, "rgba(255,190,110,0)");
    ctx.fillStyle = glow; ctx.fillRect(x,y,w,h);
  });
  ctx.globalCompositeOperation = "source-over";
}

function frame(t) {
  if (!visible) return;
  camera();
  ctx.clearRect(0,0,1448,1086);
  const time = still ? 100 : t;
  items.forEach(it => {
    const age = Math.max(0, (t - it.start) / 1000);
    // the fault disappears while the cloud hides the device
    const k = it.state === "broken" || (it.state === "repairing" && age < .6) ? 1 : 0;
    ctx.save(); effects[it.id](k, time, it.box); ctx.restore();
    if (k) damage(it, time);
    const [x,y,w,h] = it.box;
    if (it.state === "restored" && t - it.start < 3400) {
      ctx.fillStyle = "#123B5D"; ctx.fillRect(x+w/2-55, y-30, 110, 24);
      ctx.fillStyle = "#fff"; ctx.font = "bold 13px sans-serif"; ctx.textAlign = "center"; ctx.fillText("✓ " + text[lang].ok, x+w/2, y-14);
    }
  });
  lighting();
  items.forEach(it => {      // cloud and shine go above everything
    const [x,y,w] = it.box;
    if (it.state === "broken") {          // "needs care" marker
      const r = 7 + (still ? 0 : Math.sin(t/300)*2);
      oval("#fff", x+w-6, y+4, 11, 11); oval("#e0662b", x+w-6, y+4, r, r);
    }
    if (!it.start) return;
    const age = Math.max(0, (t - it.start) / 1000);
    if (it.state === "repairing" && !still) cloud(it, age);
    shine(it, age);
  });
  requestAnimationFrame(frame);
}

// pause when the hero is off screen
new IntersectionObserver(([e]) => {
  const was = visible; visible = e.isIntersecting;
  if (!was && visible) requestAnimationFrame(frame);
}).observe(root);
labels();
requestAnimationFrame(frame);
})();

// floating lights around the house
for (let i = 0; i < 12; i++) {
  const light = document.createElement("em");
  light.style.cssText = `left:${Math.random()*100}%;animation-duration:${7+Math.random()*8}s;animation-delay:${-Math.random()*12}s`;
  document.querySelector(".hm3-scenery").appendChild(light);
}
