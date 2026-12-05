(function () {
    const container = document.getElementById('track-map');
    if (!container) {
        return;
    }

    const map = L.map(container);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 18,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    fetch(container.dataset.pointsUrl)
        .then(response => {
            if (!response.ok) {
                throw new Error('Route request failed');
            }
            return response.json();
        })
        .then(points => {
            const latLngs = points.map(point => [point[0], point[1]]);
            const route = L.polyline(latLngs, { color: '#d9480f', weight: 4 }).addTo(map);

            L.circleMarker(latLngs[0], { radius: 7, color: '#2b8a3e', fillOpacity: 1 })
                .bindTooltip('Start')
                .addTo(map);

            L.circleMarker(latLngs[latLngs.length - 1], { radius: 7, color: '#c92a2a', fillOpacity: 1 })
                .bindTooltip('Finish')
                .addTo(map);

            map.fitBounds(route.getBounds(), { padding: [20, 20] });
        })
        .catch(() => {
            container.innerHTML = '<p class="text-muted p-3 mb-0">The route could not be loaded.</p>';
        });
})();