(function(){
    var svg=document.querySelector('.hm-anim svg');
    var mq=window.matchMedia('(max-width: 991px)');
    function frame(){
        if(!svg)return;
        svg.setAttribute('viewBox',mq.matches?'900 -60 640 820':'-800 -60 2400 820');
        svg.setAttribute('preserveAspectRatio',mq.matches?'xMidYMid meet':'xMaxYMid slice');
    }
    frame();
    if(mq.addEventListener)mq.addEventListener('change',frame);else mq.addListener(frame);
})();

/* Subtle mouse parallax for the hero animation (desktop only) */
(function(){
    var hero=document.getElementById('home');
    var bg=hero&&hero.querySelector('.hm-bg');
    if(!bg||window.matchMedia('(prefers-reduced-motion: reduce)').matches)return;
    hero.addEventListener('mousemove',function(e){
        var r=hero.getBoundingClientRect();
        bg.style.setProperty('--mx',((e.clientX-r.left)/r.width*2-1).toFixed(3));
        bg.style.setProperty('--my',((e.clientY-r.top)/r.height*2-1).toFixed(3));
    });
    hero.addEventListener('mouseleave',function(){
        bg.style.setProperty('--mx',0);bg.style.setProperty('--my',0);
    });
})();

/* Cards fade up when they scroll into view (animation only) */
(function(){
    var items=document.querySelectorAll('.hx-reveal');
    if(!items.length)return;
    if(!('IntersectionObserver' in window)){items.forEach(function(el){el.classList.add('in');});return;}
    var io=new IntersectionObserver(function(entries){
        entries.forEach(function(e){
            if(e.isIntersecting){e.target.classList.add('in');io.unobserve(e.target);}
        });
    },{threshold:0.15});
    items.forEach(function(el,i){el.style.transitionDelay=((i%4)*90)+'ms';io.observe(el);});
})();


;
// Home features
(function(){var b=document.getElementById('hm-demo-next'),a=document.getElementById('hm-demo-answer');if(!b||!a)return;b.addEventListener('click',function(){a.textContent=b.dataset.next;b.disabled=true;b.hidden=true;});})();
