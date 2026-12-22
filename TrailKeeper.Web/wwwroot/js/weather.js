(function () {
    const container = document.getElementById('weather-forecast');
    if (!container) {
        return;
    }

    fetch(container.dataset.url)
        .then(response => {
            // 204: no route or the weather service is unavailable; the page simply has no forecast.
            if (response.status === 204) {
                return null;
            }

            if (!response.ok) {
                throw new Error('Forecast request failed');
            }

            return response.text();
        })
        .then(html => {
            if (html === null) {
                container.remove();
                return;
            }

            container.innerHTML = html;
        })
        .catch(() => container.remove());
})();