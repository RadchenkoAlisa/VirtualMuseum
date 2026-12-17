// Сохранение выбранной темы между страницами и после перезагрузки.
(function () {
  const KEY = 'museum-theme';

  function applyTheme() {
    const leopard = localStorage.getItem(KEY) === 'leopard';
    // Класс на html переживает внутреннюю навигацию Blazor.
    document.documentElement.classList.toggle('leopard-theme', leopard);
    if (document.body) document.body.classList.toggle('leopard-theme', leopard);
    document.documentElement.dataset.museumTheme = leopard ? 'leopard' : 'classic';
    const label = document.querySelector('.theme-label');
    const icon = document.querySelector('.theme-icon');
    if (label) label.textContent = leopard ? 'Классическая тема' : 'Леопардовая тема';
    if (icon) icon.textContent = leopard ? '◈' : '✦';
  }

  window.museumTheme = {
    apply: applyTheme,
    toggle: function () {
      const next = localStorage.getItem(KEY) !== 'leopard';
      localStorage.setItem(KEY, next ? 'leopard' : 'classic');
      applyTheme();
    }
  };

  // Применяем немедленно и повторно после навигации/восстановления страницы.
  applyTheme();
  document.addEventListener('DOMContentLoaded', applyTheme);
  window.addEventListener('pageshow', applyTheme);
  document.addEventListener('enhancedload', applyTheme);

  // Если Blazor пересоздаст body или шапку, возвращаем сохранённое оформление.
  const observer = new MutationObserver(() => {
    const leopard = localStorage.getItem(KEY) === 'leopard';
    if (document.documentElement.classList.contains('leopard-theme') !== leopard ||
        (document.body && document.body.classList.contains('leopard-theme') !== leopard)) {
      applyTheme();
    }
  });
  observer.observe(document.documentElement, { childList: true, subtree: true });
})();
