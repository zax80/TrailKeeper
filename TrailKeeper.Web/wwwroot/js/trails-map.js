(function () {
    const container = document.getElementById('trails-map');
    const data = document.getElementById('trail-markers');
    if (!container || !data) {
        return;
    }

    const markers = JSON.parse(data.textContent);
    const map = L.map(container);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 18,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    if (markers.length === 0) {
        // Bulgaria, so an empty result still shows something meaningful.
        map.setView([42.7, 25.3], 7);
        return;
    }

    const group = L.featureGroup();

    markers.forEach(marker => {
        L.circleMarker([marker.latitude, marker.longitude], {
            radius: 8,
            weight: 2,
            color: '#ffffff',
            fillColor: colorFor(marker.difficultyLevel),
            fillOpacity: 0.95
        })
            .bindPopup(() => createPopup(marker))
            .addTo(group);
    });

    group.addTo(map);
    map.fitBounds(group.getBounds(), { padding: [30, 30], maxZoom: 12 });

    // Text is set with textContent, so trail names are never interpreted as HTML.
    function createPopup(marker) {
        const popup = document.createElement('div');

        const link = document.createElement('a');
        link.href = marker.url;
        link.className = 'fw-semibold';
        link.textContent = marker.name;

        const details = document.createElement('div');
        details.className = 'small text-muted';
        details.textContent = `${marker.regionName} · ${marker.difficultyName} · ${marker.lengthKm} km`;

        popup.append(link, details);
        return popup;
    }

    function colorFor(level) {
        if (level <= 2) {
            return '#2b8a3e';
        }

        if (level <= 4) {
            return '#f08c00';
        }

        return level <= 6 ? '#d9480f' : '#c92a2a';
    }
})();