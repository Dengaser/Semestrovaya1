/*
 * Поле «Изображение» в форме админки (персонажи, оружие, комнаты).
 * Можно выбрать файл или вставить ссылку. Файл сжимается прямо в браузере
 * (не больше 640 px по большей стороне) и кладётся в скрытое поле как data URL —
 * на сервер уходит обычная форма, отдельная загрузка файлов не нужна.
 */
(function () {
    'use strict';

    var MAX_SIDE = 640;
    var MIN_SIDE = 160;
    var MAX_LENGTH = 600000; // то же ограничение, что ImageRules.MaxLength на сервере
    var ALLOWED = ['image/png', 'image/jpeg', 'image/webp', 'image/gif'];
    var SAFE_SRC = /^(https?:\/\/|data:image\/)/i;

    function render(img, maxSide) {
        var scale = Math.min(1, maxSide / Math.max(img.naturalWidth, img.naturalHeight));
        var width = Math.max(1, Math.round(img.naturalWidth * scale));
        var height = Math.max(1, Math.round(img.naturalHeight * scale));

        var canvas = document.createElement('canvas');
        canvas.width = width;
        canvas.height = height;
        var context = canvas.getContext('2d');
        context.drawImage(img, 0, 0, width, height);

        // WebP сохраняет прозрачность и весит мало; если браузер его не умеет — запасной вариант JPEG
        var data = canvas.toDataURL('image/webp', 0.85);
        if (data.indexOf('data:image/webp') !== 0) {
            context.globalCompositeOperation = 'destination-over';
            context.fillStyle = '#ffffff';
            context.fillRect(0, 0, width, height);
            data = canvas.toDataURL('image/jpeg', 0.85);
        }

        return data;
    }

    function compress(file, done) {
        var reader = new FileReader();

        reader.onerror = function () {
            done('Не удалось прочитать файл.');
        };

        reader.onload = function () {
            var img = new Image();

            img.onerror = function () {
                done('Файл не похож на изображение.');
            };

            img.onload = function () {
                var side = MAX_SIDE;

                while (side >= MIN_SIDE) {
                    var data = render(img, side);
                    if (data.length <= MAX_LENGTH) {
                        done(null, data);
                        return;
                    }
                    side = Math.round(side * 0.75);
                }

                done('Изображение слишком большое даже после сжатия. Выберите файл поменьше.');
            };

            img.src = reader.result;
        };

        reader.readAsDataURL(file);
    }

    function init(box) {
        var hidden = box.querySelector('[data-image-value]');
        var fileInput = box.querySelector('[data-image-file]');
        var urlInput = box.querySelector('[data-image-url]');
        var preview = box.querySelector('[data-image-preview]');
        var clearButton = box.querySelector('[data-image-clear]');
        var status = box.querySelector('[data-image-status]');

        function setStatus(text, isBad) {
            status.textContent = text;
            status.className = 'field-hint' + (text ? (isBad ? ' is-bad' : ' is-ok') : '');
        }

        function refresh() {
            var value = hidden.value;
            var hasImage = value !== '' && SAFE_SRC.test(value);

            preview.textContent = '';
            if (hasImage) {
                var img = document.createElement('img');
                img.alt = 'Предпросмотр';
                img.src = value;
                preview.appendChild(img);
            }

            preview.hidden = !hasImage;
            clearButton.hidden = value === '';
        }

        if (/^https?:\/\//i.test(hidden.value)) {
            urlInput.value = hidden.value;
        }
        refresh();

        urlInput.addEventListener('input', function () {
            hidden.value = urlInput.value.trim();
            fileInput.value = '';
            setStatus('', false);
            refresh();
        });

        fileInput.addEventListener('change', function () {
            var file = fileInput.files && fileInput.files[0];
            if (!file) {
                return;
            }

            if (ALLOWED.indexOf(file.type) === -1) {
                setStatus('Нужен файл PNG, JPEG, WebP или GIF.', true);
                fileInput.value = '';
                return;
            }

            setStatus('Обработка изображения…', false);

            compress(file, function (error, data) {
                if (error) {
                    setStatus(error, true);
                    fileInput.value = '';
                    return;
                }

                hidden.value = data;
                urlInput.value = '';
                setStatus('Изображение готово (' + Math.round(data.length / 1024) + ' КБ). Нажмите «Сохранить».', false);
                refresh();
            });
        });

        clearButton.addEventListener('click', function () {
            hidden.value = '';
            urlInput.value = '';
            fileInput.value = '';
            setStatus('Изображение будет удалено после сохранения.', false);
            refresh();
        });
    }

    document.querySelectorAll('[data-image-field]').forEach(init);
})();
