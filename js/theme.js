/* Theme switching: change a data attribute so CSS variables update everywhere. */
function initTheme() {
  const root = document.documentElement;
  const button = document.querySelector('#theme-toggle');
  if (!button) return;
  const moon = '<path d="M20 15A9 9 0 0 1 9 4 9 9 0 1 0 20 15Z"/>';
  const sun = '<circle cx="12" cy="12" r="4"/><path d="M12 2v3m0 14v3M2 12h3m14 0h3M5 5l2 2m10 10 2 2M5 19l2-2M17 7l2-2"/>';
  function update() {
    const isDark = root.dataset.theme !== 'light';
    button.setAttribute('aria-label', isDark ? 'Switch to light mode' : 'Switch to dark mode');
    button.innerHTML = '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + (isDark ? sun : moon) + '</svg>';
  }
  button.addEventListener('click', () => {
    root.dataset.theme = root.dataset.theme === 'light' ? 'dark' : 'light';
    try { localStorage.setItem('portfolio-theme', root.dataset.theme); } catch { /* storage may be blocked */ }
    update();
  });
  update();
}
