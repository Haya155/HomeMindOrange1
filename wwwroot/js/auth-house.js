// move the front card to the back every few seconds
(() => {
    const cards = [...document.querySelectorAll(".hm-card")];
    let front = 0;
    const place = () => cards.forEach((card, i) => card.dataset.pos = (i - front + cards.length) % cards.length);
    place();

    if (matchMedia("(prefers-reduced-motion: reduce)").matches) return;
    setInterval(() => { front = (front + 1) % cards.length; place(); }, 4000);
})();
