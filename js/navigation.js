/* Track which homepage section is closest to the top of the viewport. */
function initNavigation() {
  const links = [...document.querySelectorAll('.desktop-nav a, .mobile-nav a')];
  const sections = [...document.querySelectorAll('main > section[id]')];
  if (!sections.length) {
    links.forEach(link => {
      if (link.getAttribute('href').endsWith('#projects')) {
        link.classList.add('active');
        link.setAttribute('aria-current', 'page');
      }
    });
    return;
  }
  let queued = false;
  function update() {
    queued = false;
    let current = sections[0].id;
    for (const section of sections) {
      if (section.getBoundingClientRect().top <= innerHeight * .36) current = section.id;
    }
    // Mark the final section active when the visitor reaches the bottom.
    if (scrollY + innerHeight >= document.documentElement.scrollHeight - 8) {
      current = sections[sections.length - 1].id;
    }
    // The small mobile dock has four primary destinations.
    const mobileCurrent = ['skills','education'].includes(current) ? 'projects' : current;
    links.forEach(link => {
      const target = link.hash.slice(1);
      const active = target === (link.closest('.mobile-nav') ? mobileCurrent : current);
      link.classList.toggle('active', active);
      if (active) link.setAttribute('aria-current', 'location');
      else link.removeAttribute('aria-current');
    });
  }
  addEventListener('scroll', () => {
    if (!queued) { queued = true; requestAnimationFrame(update); }
  }, {passive: true});
  addEventListener('resize', update, {passive: true});
  update();
}
