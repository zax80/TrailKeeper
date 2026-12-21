(function () {
    const forms = document.querySelectorAll('form[data-favorite-toggle]');

    forms.forEach(form => {
        form.addEventListener('submit', async event => {
            event.preventDefault();

            const button = form.querySelector('[data-favorite-button]');
            const counter = form.closest('[data-favorite]')?.querySelector('[data-favorite-count]');
            button.disabled = true;

            try {
                // FormData carries the antiforgery token that the form tag helper renders.
                const response = await fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                });

                const contentType = response.headers.get('Content-Type') || '';
                if (!response.ok || !contentType.includes('application/json')) {
                    throw new Error('Unexpected response');
                }

                render(button, counter, await response.json());
            } catch {
                // For example an expired login: fall back to the normal form post.
                form.submit();
            } finally {
                button.disabled = false;
            }
        });
    });

    function render(button, counter, state) {
        button.textContent = state.isFavorite ? '★ Saved' : '☆ Save';
        button.classList.toggle('btn-warning', state.isFavorite);
        button.classList.toggle('btn-outline-warning', !state.isFavorite);
        button.setAttribute('aria-pressed', state.isFavorite ? 'true' : 'false');

        if (counter) {
            counter.textContent = describe(state.favoritesCount);
        }
    }

    function describe(count) {
        if (count === 0) {
            return 'Not saved by anyone yet';
        }

        return count === 1 ? 'Saved by 1 hiker' : `Saved by ${count} hikers`;
    }
})();