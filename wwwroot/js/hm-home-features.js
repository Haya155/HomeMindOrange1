/* Public homepage role tour. The existing home.js handles the AI demo. */
(function(){
    var root=document.getElementById('how-it-works');
    if(!root)return;
    var tabs=Array.from(root.querySelectorAll('.hm-role-tab[role="tab"]'));
    var panels=Array.from(root.querySelectorAll('.hm-journey-panel[role="tabpanel"]'));
    if(!tabs.length||tabs.length!==panels.length)return;
    function select(index,focus){
        tabs.forEach(function(tab,i){
            var active=i===index;
            tab.classList.toggle('is-active',active);
            tab.setAttribute('aria-selected',String(active));
            tab.tabIndex=active?0:-1;
            var panel=panels.find(function(p){return p.id===tab.getAttribute('aria-controls');});
            if(panel){
                panel.classList.toggle('is-active',active);
                panel.setAttribute('aria-hidden',String(!active));
                if(active)panel.removeAttribute('inert');
                else panel.setAttribute('inert','');
            }
        });
        if(focus)tabs[index].focus();
    }
    tabs.forEach(function(tab,index){
        tab.addEventListener('click',function(){select(index,false);});
        tab.addEventListener('keydown',function(e){
            var next=index,rtl=getComputedStyle(root).direction==='rtl';
            if(e.key==='ArrowRight')next=(index+(rtl?-1:1)+tabs.length)%tabs.length;
            else if(e.key==='ArrowLeft')next=(index+(rtl?1:-1)+tabs.length)%tabs.length;
            else if(e.key==='Home')next=0;
            else if(e.key==='End')next=tabs.length-1;
            else return;
            e.preventDefault();select(next,true);
        });
    });
    select(0,false);
})();

/* Home-only section navigation: one active link for every visible public section. */
(function(){
    var nav=document.querySelector('body.hm-public-home .home-navbar');
    var hero=document.getElementById('hm3');
    if(!nav||!hero)return;
    var links=Array.from(nav.querySelectorAll('.navbar-nav a.nav-link, .hm-nav-features a.dropdown-item'));
    var menuToggle=nav.querySelector('#hmFeaturesMenu');
    var homeLink=links.find(function(a){return !a.hash&&a.classList.contains('active');});
    if(!homeLink)return;
    var sectionIds=['services','how-it-works','ai-experience','smart-decision'];
    var sections=sectionIds.map(function(id){
        return {id:id,element:document.getElementById(id),link:links.find(function(a){return a.hash==='#'+id;})};
    }).filter(function(s){return s.element&&s.link;});
    var localHashes=sectionIds.map(function(id){return '#'+id;}).concat('#roles');
    var featuresHashes=['#ai-experience','#smart-decision'];
    var scheduled=false;
    function setActive(link){
        links.forEach(function(a){
            a.classList.toggle('active',a===link);
            if(a===link)a.setAttribute('aria-current',a===homeLink?'page':'location');
            else a.removeAttribute('aria-current');
        });
        if(menuToggle)menuToggle.classList.toggle('active',!!link&&featuresHashes.indexOf(link.hash)!==-1);
    }
    function updateActive(){
        scheduled=false;
        var line=115,active=homeLink;
        sections.forEach(function(s){
            if(s.element.getBoundingClientRect().top<=line)active=s.link;
        });
        setActive(active);
    }
    function schedule(){if(!scheduled){scheduled=true;requestAnimationFrame(updateActive);}}
    function closeMenu(){
        var bs=window.bootstrap,menu=nav.querySelector('#mainNavbar');
        if(menuToggle&&menuToggle.getAttribute('aria-expanded')==='true'&&bs&&bs.Dropdown){
            bs.Dropdown.getOrCreateInstance(menuToggle).hide();
        }
        if(menu&&menu.classList.contains('show')&&bs&&bs.Collapse){
            bs.Collapse.getOrCreateInstance(menu,{toggle:false}).hide();
        }
    }
    function jump(hash,record){
        if(localHashes.indexOf(hash)===-1)return false;
        var target=document.getElementById(hash.slice(1));
        if(!target)return false;
        closeMenu();
        document.documentElement.classList.remove('hm3-snap');
        if(record&&location.hash!==hash)history.pushState(null,'',hash);
        var top=Math.max(0,target.getBoundingClientRect().top+window.scrollY-94);
        window.scrollTo({top:top,behavior:'instant'});
        schedule();
        return true;
    }
    // Preserve all previous #roles links (including the footer) as aliases for the role section.
    document.addEventListener('click',function(e){
        if(e.defaultPrevented||e.button!==0||e.metaKey||e.ctrlKey||e.shiftKey||e.altKey)return;
        var a=e.target.closest('a[href]');
        if(!a||a.target==='_blank'||a.hasAttribute('download'))return;
        if(localHashes.indexOf(a.hash)===-1||a.origin!==location.origin||a.pathname!==homeLink.pathname)return;
        if(jump(a.hash,true))e.preventDefault();
    });
    window.addEventListener('scroll',schedule,{passive:true});
    window.addEventListener('resize',schedule,{passive:true});
    window.addEventListener('popstate',function(){if(!jump(location.hash,false))schedule();});
    if(localHashes.indexOf(location.hash)!==-1){
        if(document.readyState==='complete')requestAnimationFrame(function(){jump(location.hash,false);});
        else window.addEventListener('load',function(){jump(location.hash,false);},{once:true});
    }
    schedule();
})();
