// "Where am I on the route": everything happens in the browser; the position is never sent to the server.
window.TrailKeeper = window.TrailKeeper || {};

window.TrailKeeper.enableRoutePosition = function (map, points, totalKm) {
    const OFF_ROUTE_METRES = 100;
    const ELEVATION_NOISE_METRES = 3;
    const EARTH_RADIUS_KM = 6371.0088;

    const button = document.getElementById('locate-button');
    const panel = document.getElementById('route-position');

    if (!button || !panel || !('geolocation' in navigator) || points.length < 2) {
        return;
    }

    const route = buildRoute(points, totalKm);
    let watchId = null;
    let marker = null;
    let accuracyCircle = null;
    let wakeLock = null;
    let lastAlongKm = null;
    let hasCentered = false;

    button.hidden = false;
    button.addEventListener('click', () => (watchId === null ? start() : stop()));

    function start() {
        if (!window.isSecureContext) {
            show('Your position is only available over HTTPS.');
            return;
        }

        button.textContent = '■ Stop showing my position';
        button.classList.replace('btn-outline-primary', 'btn-primary');
        show('Waiting for GPS…');

        watchId = navigator.geolocation.watchPosition(onPosition, onError, {
            enableHighAccuracy: true,
            maximumAge: 5000,
            timeout: 30000
        });

        requestWakeLock();
    }

    function stop() {
        if (watchId !== null) {
            navigator.geolocation.clearWatch(watchId);
        }

        watchId = null;
        lastAlongKm = null;
        hasCentered = false;
        marker?.remove();
        accuracyCircle?.remove();
        marker = accuracyCircle = null;

        releaseWakeLock();
        window.TrailKeeper.profilePosition?.hide();

        button.textContent = '📍 Show my position';
        button.classList.replace('btn-primary', 'btn-outline-primary');
        panel.hidden = true;
    }

    function onPosition(position) {
        const { latitude, longitude, accuracy, altitude } = position.coords;
        const latLng = [latitude, longitude];

        if (!marker) {
            accuracyCircle = L.circle(latLng, { radius: accuracy, weight: 1, color: '#1c7ed6', fillOpacity: 0.1 }).addTo(map);
            marker = L.circleMarker(latLng, { radius: 8, weight: 3, color: '#ffffff', fillColor: '#1c7ed6', fillOpacity: 1 }).addTo(map);
        } else {
            marker.setLatLng(latLng);
            accuracyCircle.setLatLng(latLng).setRadius(accuracy);
        }

        if (!hasCentered) {
            map.setView(latLng, Math.max(map.getZoom(), 15));
            hasCentered = true;
        } else if (!map.getBounds().contains(latLng)) {
            map.panTo(latLng);
        }

        const nearest = nearestOnRoute(latitude, longitude);
        lastAlongKm = nearest.alongKm;

        // Phones often report no altitude or one that is tens of metres off, so it is only shown as a hint.
        const gpsAltitude = typeof altitude === 'number' ? ` (GPS ${Math.round(altitude)} m)` : '';
        const accuracyText = `GPS accuracy ±${Math.round(accuracy)} m`;

        if (nearest.distanceM > OFF_ROUTE_METRES) {
            window.TrailKeeper.profilePosition?.hide();
            show(`⚠ You are ${formatMetres(nearest.distanceM)} away from the route${gpsAltitude}. ${accuracyText}.`, true);
            return;
        }

        window.TrailKeeper.profilePosition?.show(nearest.alongKm);

        const remainingKm = Math.max(route.totalKm - nearest.alongKm, 0);
        const remainingAscent = Math.max(route.totalGain - gainAt(nearest.alongKm), 0);
        const routeAltitude = elevationAt(nearest.alongKm);
        const altitudeText = routeAltitude !== null
            ? ` · altitude ≈ ${Math.round(routeAltitude)} m${gpsAltitude}`
            : gpsAltitude;

        show(`On the route · ${nearest.alongKm.toFixed(1)} km done · ` +
            `${remainingKm.toFixed(1)} km and ${Math.round(remainingAscent)} m of ascent to the finish` +
            `${altitudeText} · ${accuracyText}.`);
    }

    function onError(error) {
        const messages = {
            1: 'Location access was denied. Allow it in the browser settings to see your position.',
            2: 'Your position is not available right now. Try again outdoors.',
            3: 'The GPS did not answer in time. Still trying…'
        };

        show(messages[error.code] || 'Your position could not be determined.', true);

        if (error.code === 1) {
            stop();
            show(messages[1], true);
        }
    }

    function show(text, isWarning = false) {
        panel.textContent = text;
        panel.classList.toggle('alert-warning', isWarning);
        panel.classList.toggle('alert-light', !isWarning);
        panel.hidden = false;
    }

    // The closest point of the route. Coordinates are projected to metres around the hiker, which is
    // accurate enough at this scale. On out-and-back routes both legs are equally close, so a point near
    // the previous position wins: the hiker doesn't jump to the other leg.
    function nearestOnRoute(latitude, longitude) {
        const kx = 111320 * Math.cos(latitude * Math.PI / 180);
        const ky = 110540;
        let best = { score: Infinity, distanceM: Infinity, alongKm: 0 };

        for (let i = 1; i < route.points.length; i++) {
            const ax = (route.points[i - 1][1] - longitude) * kx;
            const ay = (route.points[i - 1][0] - latitude) * ky;
            const bx = (route.points[i][1] - longitude) * kx;
            const by = (route.points[i][0] - latitude) * ky;

            const dx = bx - ax;
            const dy = by - ay;
            const lengthSquared = dx * dx + dy * dy;
            const t = lengthSquared > 0 ? Math.min(Math.max(-(ax * dx + ay * dy) / lengthSquared, 0), 1) : 0;

            const distanceM = Math.hypot(ax + t * dx, ay + t * dy);
            const alongKm = route.cumulativeKm[i - 1] + t * (route.cumulativeKm[i] - route.cumulativeKm[i - 1]);
            const jumpPenalty = lastAlongKm === null ? 0 : Math.abs(alongKm - lastAlongKm) * 1000 * 0.05;
            const score = distanceM + jumpPenalty;

            if (score < best.score) {
                best = { score, distanceM, alongKm };
            }
        }

        return best;
    }

    // Ascent climbed up to a distance along the route, interpolated between points.
    function gainAt(alongKm) {
        const index = route.cumulativeKm.findIndex(km => km >= alongKm);
        if (index <= 0) {
            return index === 0 ? 0 : route.totalGain;
        }

        const from = route.cumulativeKm[index - 1];
        const to = route.cumulativeKm[index];
        const t = to > from ? (alongKm - from) / (to - from) : 0;

        return route.gain[index - 1] + t * (route.gain[index] - route.gain[index - 1]);
    }

    // Altitude of the route at a distance along it, from the elevations in the GPX file.
    function elevationAt(alongKm) {
        const index = route.cumulativeKm.findIndex(km => km >= alongKm);
        const last = route.elevations.length - 1;

        if (index <= 0) {
            return index === 0 ? route.elevations[0] : route.elevations[last];
        }

        const before = route.elevations[index - 1];
        const after = route.elevations[index];

        if (before === null || after === null) {
            return before ?? after;
        }

        const from = route.cumulativeKm[index - 1];
        const to = route.cumulativeKm[index];
        const t = to > from ? (alongKm - from) / (to - from) : 0;

        return before + t * (after - before);
    }

    function buildRoute(rawPoints, storedTotalKm) {
        const cumulativeKm = [0];
        for (let i = 1; i < rawPoints.length; i++) {
            cumulativeKm.push(cumulativeKm[i - 1] + haversineKm(rawPoints[i - 1], rawPoints[i]));
        }

        // Match the length shown on the page, as the elevation profile does.
        const measured = cumulativeKm[cumulativeKm.length - 1];
        const scale = measured > 0 && storedTotalKm > 0 ? storedTotalKm / measured : 1;
        const scaled = cumulativeKm.map(km => km * scale);

        // Same rule as the server: climbs smaller than the noise threshold don't count.
        const gain = [];
        const elevations = [];
        let total = 0;
        let reference = null;

        for (const point of rawPoints) {
            const elevation = point[2];
            elevations.push(typeof elevation === 'number' ? elevation : null);

            if (typeof elevation === 'number') {
                if (reference === null) {
                    reference = elevation;
                } else if (elevation - reference >= ELEVATION_NOISE_METRES) {
                    total += elevation - reference;
                    reference = elevation;
                } else if (reference - elevation >= ELEVATION_NOISE_METRES) {
                    reference = elevation;
                }
            }

            gain.push(total);
        }

        return { points: rawPoints, cumulativeKm: scaled, totalKm: scaled[scaled.length - 1], gain, totalGain: total, elevations };
    }

    function haversineKm(from, to) {
        const r = Math.PI / 180;
        const dLat = (to[0] - from[0]) * r;
        const dLon = (to[1] - from[1]) * r;
        const a = Math.sin(dLat / 2) ** 2 + Math.cos(from[0] * r) * Math.cos(to[0] * r) * Math.sin(dLon / 2) ** 2;

        return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(a));
    }

    function formatMetres(metres) {
        return metres >= 1000 ? `${(metres / 1000).toFixed(1)} km` : `${Math.round(metres)} m`;
    }

    // Keeps the screen on while the position is shown; the browser drops the lock when the tab is hidden.
    async function requestWakeLock() {
        if (!('wakeLock' in navigator)) {
            return;
        }

        try {
            wakeLock = await navigator.wakeLock.request('screen');
        } catch {
            wakeLock = null;
        }
    }

    function releaseWakeLock() {
        wakeLock?.release().catch(() => { });
        wakeLock = null;
    }

    document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'visible' && watchId !== null) {
            requestWakeLock();
        }
    });
};
