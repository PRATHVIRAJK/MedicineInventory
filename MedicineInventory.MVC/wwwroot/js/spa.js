(function () {
    var CONTENT_SELECTOR = '#app-content';

    function getContent() {
        return document.querySelector(CONTENT_SELECTOR);
    }

    function parseValidation(container) {
        if (window.jQuery && window.jQuery.validator && window.jQuery.validator.unobtrusive) {
            window.jQuery.validator.unobtrusive.parse(container);
        }
    }

    function isSameOrigin(url) {
        try {
            return new URL(url, window.location.href).origin === window.location.origin;
        } catch (e) {
            return false;
        }
    }

    function fetchAndRender(url, fetchOptions, pushUrl) {
        var options = Object.assign({ credentials: 'same-origin' }, fetchOptions);
        options.headers = Object.assign({ 'X-Requested-With': 'fetch' }, fetchOptions.headers || {});

        return fetch(url, options).then(function (response) {
            if (!response.ok) {
                getContent().innerHTML = '<div class="alert alert-danger">Something went wrong loading this page.</div>';
                if (pushUrl) {
                    history.pushState({ ajax: true }, '', pushUrl);
                }
                return;
            }

            var redirectTo = response.headers.get('X-Redirect-To');
            if (redirectTo) {
                return fetchAndRender(redirectTo, { method: 'GET' }, redirectTo);
            }

            var title = response.headers.get('X-Page-Title');

            return response.text().then(function (html) {
                var container = getContent();
                container.innerHTML = html;

                if (title) {
                    document.title = title + ' - MedicineInventory.MVC';
                }

                parseValidation(container);
                window.scrollTo(0, 0);

                if (pushUrl) {
                    history.pushState({ ajax: true }, '', pushUrl);
                }
            });
        });
    }

    function navigate(url) {
        return fetchAndRender(url, { method: 'GET' }, url);
    }

    function onClick(e) {
        var anchor = e.target.closest('a');
        if (!anchor || anchor.hasAttribute('data-no-ajax') || anchor.target === '_blank' || anchor.hasAttribute('download')) {
            return;
        }

        var href = anchor.getAttribute('href');
        if (!href || href.charAt(0) === '#' || href.indexOf('mailto:') === 0 || href.indexOf('tel:') === 0 || !isSameOrigin(anchor.href)) {
            return;
        }

        e.preventDefault();
        navigate(anchor.href);
    }

    function onSubmit(e) {
        var form = e.target;
        if (!(form instanceof HTMLFormElement) || form.hasAttribute('data-no-ajax')) {
            return;
        }

        e.preventDefault();

        var method = (form.getAttribute('method') || 'GET').toUpperCase();
        var action = form.getAttribute('action') || window.location.pathname;
        var formData = new FormData(form);

        if (method === 'GET') {
            var params = new URLSearchParams(formData);
            var url = action.split('?')[0] + (params.toString() ? '?' + params.toString() : '');
            navigate(url);
            return;
        }

        fetchAndRender(action, { method: 'POST', body: new URLSearchParams(formData) }, null);
    }

    window.addEventListener('popstate', function () {
        fetchAndRender(window.location.href, { method: 'GET' }, null);
    });

    document.addEventListener('click', onClick);
    document.addEventListener('submit', onSubmit);

    history.replaceState({ ajax: true }, '', window.location.href);
})();
