/*
 * Небольшой визуальный (WYSIWYG) редактор для текста статей: contenteditable + панель кнопок.
 * Сторонних библиотек нет. Результат (HTML) кладётся в скрытое поле формы; сервер всё равно
 * очищает разметку и оставляет только безопасные теги.
 */
(function () {
    'use strict';

    try {
        document.execCommand('defaultParagraphSeparator', false, 'p');
    } catch (e) { /* старый браузер — не критично */ }

    var tools = [
        { label: 'B', title: 'Жирный', run: function () { document.execCommand('bold'); } },
        { label: 'I', title: 'Курсив', run: function () { document.execCommand('italic'); } },
        { label: 'U', title: 'Подчёркнутый', run: function () { document.execCommand('underline'); } },
        { label: 'H2', title: 'Заголовок', run: function () { document.execCommand('formatBlock', false, 'h2'); } },
        { label: 'H3', title: 'Подзаголовок', run: function () { document.execCommand('formatBlock', false, 'h3'); } },
        { label: '¶', title: 'Обычный абзац', run: function () { document.execCommand('formatBlock', false, 'p'); } },
        { label: '• Список', title: 'Маркированный список', run: function () { document.execCommand('insertUnorderedList'); } },
        { label: '1. Список', title: 'Нумерованный список', run: function () { document.execCommand('insertOrderedList'); } },
        { label: '❝', title: 'Цитата', run: function () { document.execCommand('formatBlock', false, 'blockquote'); } },
        {
            label: '🔗', title: 'Ссылка', run: function () {
                var url = window.prompt('Адрес ссылки (https://… или /wiki/…):', 'https://');
                if (url) {
                    document.execCommand('createLink', false, url);
                }
            }
        },
        { label: '✕', title: 'Убрать форматирование', run: function () { document.execCommand('removeFormat'); } }
    ];

    document.querySelectorAll('[data-wysiwyg]').forEach(function (box) {
        var textarea = box.querySelector('textarea');
        if (!textarea) {
            return;
        }

        var toolbar = document.createElement('div');
        toolbar.className = 'wysiwyg-toolbar';

        var area = document.createElement('div');
        area.className = 'wysiwyg-area';
        area.contentEditable = 'true';
        area.innerHTML = textarea.value; // в поле лежит уже очищенный сервером HTML

        function sync() {
            textarea.value = area.innerHTML;
        }

        tools.forEach(function (tool) {
            var button = document.createElement('button');
            button.type = 'button';
            button.textContent = tool.label;
            button.title = tool.title;
            // mousedown + preventDefault: выделение в тексте не теряется при нажатии на кнопку
            button.addEventListener('mousedown', function (event) {
                event.preventDefault();
                area.focus();
                tool.run();
                sync();
            });
            toolbar.appendChild(button);
        });

        area.addEventListener('input', sync);

        box.insertBefore(toolbar, textarea);
        box.insertBefore(area, textarea);
        textarea.hidden = true;

        var form = box.closest('form');
        if (form) {
            // Capture: значение поля должно обновиться раньше, чем сработает клиентская проверка формы
            form.addEventListener('submit', sync, true);
        }
    });
})();
