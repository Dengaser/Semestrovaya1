/* Поведение сайта: подсказки поиска (AJAX), счётчики символов, комментарии без перезагрузки, проверка логина (AJAX). */
(function () {
    'use strict';

    var base = document.body.dataset.base || '';

    // ---------- уведомления ----------
    function toast(message, type) {
        var box = document.getElementById('toasts');
        if (!box) {
            return;
        }

        var item = document.createElement('div');
        item.className = 'toast' + (type ? ' toast--' + type : '');
        item.textContent = message;
        box.appendChild(item);

        setTimeout(function () {
            item.remove();
        }, 4500);
    }

    window.CluedoToast = toast;

    // ---------- подсказки в поиске (AJAX) ----------
    var searchInput = document.getElementById('site-search');
    var suggest = document.getElementById('search-suggest');

    if (searchInput && suggest && window.fetch) {
        var timer = null;
        var controller = null;

        var hideSuggest = function () {
            suggest.hidden = true;
            suggest.innerHTML = '';
        };

        var renderSuggest = function (items) {
            suggest.innerHTML = '';

            if (!items.length) {
                var empty = document.createElement('div');
                empty.className = 'suggest__empty';
                empty.textContent = 'Ничего не найдено';
                suggest.appendChild(empty);
            }

            items.forEach(function (item) {
                var link = document.createElement('a');
                link.href = item.href && item.href.charAt(0) === '/' ? item.href : '#';

                var title = document.createElement('span');
                title.textContent = item.title;

                var kind = document.createElement('small');
                kind.textContent = item.kind;

                link.appendChild(title);
                link.appendChild(kind);
                suggest.appendChild(link);
            });

            suggest.hidden = false;
        };

        searchInput.addEventListener('input', function () {
            var query = searchInput.value.trim();
            clearTimeout(timer);

            if (query.length < 2) {
                hideSuggest();
                return;
            }

            // Небольшая задержка, чтобы не отправлять запрос на каждую букву
            timer = setTimeout(function () {
                if (controller) {
                    controller.abort();
                }

                controller = 'AbortController' in window ? new AbortController() : null;

                fetch((searchInput.dataset.suggestUrl || base + '/api/search') + '?q=' + encodeURIComponent(query), {
                    headers: { 'X-Requested-With': 'XMLHttpRequest' },
                    signal: controller ? controller.signal : undefined
                })
                    .then(function (response) {
                        if (!response.ok) {
                            throw new Error('search failed');
                        }
                        return response.json();
                    })
                    .then(renderSuggest)
                    .catch(function (error) {
                        if (!error || error.name !== 'AbortError') {
                            hideSuggest();
                        }
                    });
            }, 250);
        });

        searchInput.addEventListener('keydown', function (event) {
            if (event.key === 'Escape') {
                hideSuggest();
            }
        });

        document.addEventListener('click', function (event) {
            if (event.target !== searchInput && !suggest.contains(event.target)) {
                hideSuggest();
            }
        });
    }

    // ---------- счётчик символов ----------
    function attachCounter(el) {
        var max = parseInt(el.dataset.counter, 10);
        if (!max || max <= 0) {
            return null;
        }

        var counter = document.createElement('div');
        counter.className = 'counter';
        el.insertAdjacentElement('afterend', counter);

        var update = function () {
            var length = el.value.length;
            counter.textContent = length + ' / ' + max;
            counter.classList.toggle('is-near', length > max * 0.9 && length <= max);
            counter.classList.toggle('is-over', length > max);
        };

        el.addEventListener('input', update);
        update();
        return update;
    }

    var counterUpdaters = [];
    document.querySelectorAll('textarea[data-counter], input[data-counter]').forEach(function (el) {
        var update = attachCounter(el);
        if (update) {
            counterUpdaters.push(update);
        }
    });

    // ---------- подтверждение удаления ----------
    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (!window.confirm(form.dataset.confirm)) {
                event.preventDefault();
            }
        });
    });

    // ---------- комментарии без перезагрузки страницы (AJAX) ----------
    var commentForm = document.getElementById('comment-form');
    var commentList = document.getElementById('comments-list');

    function refreshCommentsState() {
        if (!commentList) {
            return;
        }

        var count = commentList.children.length;
        var counter = document.getElementById('comments-count');
        var empty = document.getElementById('comments-empty');

        if (counter) {
            counter.textContent = count ? '(' + count + ')' : '';
        }

        if (empty) {
            empty.hidden = count > 0;
        }
    }

    function appendComment(comment) {
        var item = document.createElement('li');
        item.className = 'comment comment--new';

        var head = document.createElement('div');
        head.className = 'comment__head';

        var name = document.createElement('strong');
        name.textContent = comment.authorName;

        var date = document.createElement('span');
        date.className = 'muted';
        date.textContent = ' ' + comment.date;

        var text = document.createElement('p');
        text.textContent = comment.text;

        head.appendChild(name);
        head.appendChild(date);
        item.appendChild(head);
        item.appendChild(text);
        commentList.appendChild(item);
    }

    function showCommentErrors(messages) {
        var box = document.getElementById('comment-errors');
        if (!box) {
            return;
        }

        box.innerHTML = '';
        messages.forEach(function (message) {
            var li = document.createElement('li');
            li.textContent = message;
            box.appendChild(li);
        });
        box.hidden = messages.length === 0;
    }

    refreshCommentsState();

    if (commentForm && commentList && window.fetch && window.URLSearchParams) {
        commentForm.addEventListener('submit', function (event) {
            // Отправляем сами, без перезагрузки; если JS выключен — сработает обычная отправка формы
            event.preventDefault();
            showCommentErrors([]);

            if (window.CluedoValidate && !window.CluedoValidate.validateForm(commentForm)) {
                return;
            }

            var button = commentForm.querySelector('button[type="submit"]');
            button.disabled = true;

            fetch(commentForm.action, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8',
                    'X-Requested-With': 'XMLHttpRequest'
                },
                body: new URLSearchParams(new FormData(commentForm)).toString()
            })
                .then(function (response) {
                    return response.json().then(function (data) {
                        return { ok: response.ok, data: data };
                    });
                })
                .then(function (result) {
                    if (result.ok && result.data.success) {
                        appendComment(result.data.comment);
                        commentForm.reset();
                        counterUpdaters.forEach(function (update) { update(); });
                        refreshCommentsState();
                        toast('Комментарий добавлен.', 'ok');
                        return;
                    }

                    var fields = result.data.fields || {};
                    Object.keys(fields).forEach(function (name) {
                        var input = commentForm.elements[name];
                        if (input && window.CluedoValidate) {
                            window.CluedoValidate.showError(input, fields[name]);
                        }
                    });

                    showCommentErrors(result.data.errors || ['Не удалось отправить комментарий.']);
                    toast('Комментарий не отправлен: проверьте введённые данные.', 'error');
                })
                .catch(function () {
                    toast('Не удалось связаться с сервером. Попробуйте ещё раз.', 'error');
                })
                .then(function () {
                    button.disabled = false;
                });
        });
    }

    // ---------- проверка логина при регистрации (AJAX) ----------
    var loginInput = document.getElementById('reg-login');
    var loginStatus = document.getElementById('login-status');

    if (loginInput && loginStatus && loginInput.dataset.checkUrl && window.fetch) {
        var loginTimer = null;
        var defaultHint = loginStatus.textContent;

        loginInput.addEventListener('input', function () {
            clearTimeout(loginTimer);
            var value = loginInput.value.trim();
            loginStatus.className = 'field-hint';

            if (!value) {
                loginStatus.textContent = defaultHint;
                return;
            }

            loginTimer = setTimeout(function () {
                fetch(loginInput.dataset.checkUrl + '?login=' + encodeURIComponent(value))
                    .then(function (response) { return response.json(); })
                    .then(function (data) {
                        if (loginInput.value.trim() !== value) {
                            return; // пользователь уже ввёл другое значение
                        }

                        loginStatus.textContent = data.message;
                        loginStatus.className = 'field-hint ' + (data.valid && data.available ? 'is-ok' : 'is-bad');
                    })
                    .catch(function () { /* подсказка необязательна: сервер всё равно проверит логин */ });
            }, 350);
        });
    }
})();
