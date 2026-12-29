/* Entry point: deferred scripts load first, then each feature initializes. */
document.addEventListener('DOMContentLoaded', () => {
  initTheme();
  initNavigation();
  initAnimations();
  initContact();
  document.querySelectorAll('.year').forEach(el => el.textContent = new Date().getFullYear());
});
