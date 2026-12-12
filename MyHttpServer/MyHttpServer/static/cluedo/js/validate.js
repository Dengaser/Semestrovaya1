/*
 * Клиентская проверка форм. Правила читаются из data-атрибутов полей — те же правила
 * сервер применяет сам (повторная проверка на сервере обязательна: браузер можно обойти).
 *
 * Атрибуты поля: data-label, data-required="true", data-minlength, data-maxlength,
 * data-pattern (регулярное выражение), data-message (текст ошибки для pattern),
 * data-type="number" + data-min / data-max, data-match="id другого поля".
 * Рядом с полем должен быть блок .field-error.
 */
(function () {
    'use strict';

    function fieldBox(el) {
        return el.closest('.field') || el.parentElement;
    }

    function showError(el, message) {
        var box = fieldBox(el);
        var target = box ? box.querySelector('.field-error') : null;

        if (target) {
            target.textContent = message || '';
        }

        if (box) {
            box.classList.toggle('invalid', !!message);
        }
    }

    function num(value) {
        var n = parseInt(value, 10);
        return isNaN(n) ? null : n;
    }

    /** Возвращает текст ошибки или пустую строку, если значение подходит. */
    function check(el) {
        if (el.readOnly || el.disabled) {
            return '';
        }

        var label = el.dataset.label || 'Поле';
        var value = (el.value || '').trim();

        if (!value) {
            return el.dataset.required === 'true' ? 'Поле «' + label + '» обязательно для заполнения.' : '';
        }

        var min = num(el.dataset.minlength);
        if (min && value.length < min) {
            return 'Поле «' + label + '»: минимум символов — ' + min + '.';
        }

        var max = num(el.dataset.maxlength);
        if (max && value.length > max) {
            return 'Поле «' + label + '»: максимум символов — ' + max + '.';
        }

        if (el.dataset.pattern) {
            var re = null;
            try {
                re = new RegExp(el.dataset.pattern, 'u');
            } catch (e) {
                re = null; // некорректное выражение не должно ломать форму — проверит сервер
            }

            if (re && !re.test(value)) {
                return el.dataset.message || 'Поле «' + label + '» заполнено в неверном формате.';
            }
        }

        if (el.dataset.type === 'number') {
            if (!/^-?\d+$/.test(value)) {
                return 'Поле «' + label + '» должно быть целым числом.';
            }

            var n = parseInt(value, 10);
            var lo = num(el.dataset.min);
            var hi = num(el.dataset.max);

            if ((lo !== null && n < lo) || (hi !== null && n > hi)) {
                return 'Поле «' + label + '»: допустимые значения — от ' + (lo !== null ? lo : '−∞') + ' до ' + (hi !== null ? hi : '∞') + '.';
            }
        }

        if (el.dataset.match) {
            var other = document.getElementById(el.dataset.match);
            if (other && other.value !== el.value) {
                return el.dataset.matchMessage || 'Значения не совпадают.';
            }
        }

        return '';
    }

    function validateField(el) {
        var message = check(el);
        showError(el, message);
        return message === '';
    }

    /** Проверяет все поля формы; первое неверное получает фокус. */
    function validateForm(form) {
        var first = null;

        form.querySelectorAll('[data-label]').forEach(function (el) {
            if (!validateField(el) && !first) {
                first = el;
            }
        });

        if (first) {
            var target = first.hidden ? fieldBox(first) : first;
            if (target && target.scrollIntoView) {
                target.scrollIntoView({ block: 'center', behavior: 'smooth' });
            }
            if (!first.hidden && first.focus) {
                first.focus({ preventScroll: true });
            }
        }

        return first === null;
    }

    window.CluedoValidate = { validateForm: validateForm, validateField: validateField, showError: showError };

    document.querySelectorAll('form[data-validate]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (!validateForm(form)) {
                event.preventDefault();
                if (window.CluedoToast) {
                    window.CluedoToast('Исправьте ошибки в форме и попробуйте снова.', 'error');
                }
            }
        });

        // Проверяем поле, когда пользователь из него вышел; после первой ошибки — сразу при вводе
        form.addEventListener('focusout', function (event) {
            if (event.target.matches && event.target.matches('[data-label]')) {
                validateField(event.target);
            }
        });

        form.addEventListener('input', function (event) {
            var el = event.target;
            if (el.matches && el.matches('[data-label]') && fieldBox(el).classList.contains('invalid')) {
                validateField(el);
            }
        });
    });
})();
