(function () {
  'use strict';
  var stored = null;
  try { stored = localStorage.getItem('studyabroad-theme'); } catch (_) { /* Storage may be unavailable. */ }
  var theme = stored === 'dark' || stored === 'light' ? stored :
    (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
  document.documentElement.dataset.theme = theme;
  document.addEventListener('DOMContentLoaded', function () {
    var button = document.getElementById('theme-toggle');
    if (!button) return;
    function update() {
      var dark = document.documentElement.dataset.theme === 'dark';
      button.setAttribute('aria-pressed', String(dark));
      button.setAttribute('aria-label', dark ? 'Use light theme' : 'Use dark theme');
      button.textContent = dark ? 'Light theme' : 'Dark theme';
    }
    update();
    button.hidden = false;
    button.addEventListener('click', function () {
      var next = document.documentElement.dataset.theme === 'dark' ? 'light' : 'dark';
      document.documentElement.dataset.theme = next;
      try { localStorage.setItem('studyabroad-theme', next); } catch (_) { /* Current page still updates. */ }
      update();
    });
  });
}());
