/* Progressive enhancement: content remains visible if JS or motion is disabled. */
function initAnimations() {
  const reduce = matchMedia('(prefers-reduced-motion: reduce)');
  if (reduce.matches) return;

  // Reveal content as it enters the viewport.
  if ('IntersectionObserver' in window) {
    const items = document.querySelectorAll('.reveal');
    const observer = new IntersectionObserver(entries => {
      entries.forEach(entry => {
        if (entry.isIntersecting) {
          entry.target.classList.add('is-visible');
          observer.unobserve(entry.target);
        }
      });
    }, {threshold: .08});
    document.documentElement.classList.add('motion-ready');
    items.forEach(item => observer.observe(item));
    reduce.addEventListener('change', () => {
      if (reduce.matches) document.documentElement.classList.remove('motion-ready');
    });
  }

  // Tilt only on devices with a fine pointer, so touch scrolling is unaffected.
  const fine = matchMedia('(hover: hover) and (pointer: fine)');
  document.querySelectorAll('.tilt-card').forEach(card => {
    card.addEventListener('pointermove', event => {
      if (!fine.matches || reduce.matches) return;
      const r = card.getBoundingClientRect();
      const rx = ((event.clientY-r.top)/r.height-.5)*-5;
      const ry = ((event.clientX-r.left)/r.width-.5)*5;
      card.style.transform = 'perspective(900px) rotateX('+rx+'deg) rotateY('+ry+'deg)';
    });
    card.addEventListener('pointerleave', () => card.style.transform = '');
  });

  // Type the role once; it does not loop or distract from reading.
  const role = document.querySelector('#role-text');
  if (role) {
    const text = role.textContent;
    let i = 0;
    role.textContent = '';
    role.classList.add('typing');
    role.setAttribute('aria-label', text);
    const timer = setInterval(() => {
      if (reduce.matches || i >= text.length) {
        clearInterval(timer);
        role.textContent = text;
        role.classList.remove('typing');
        return;
      }
      role.textContent = text.slice(0, ++i);
    }, 38);
  }
}
