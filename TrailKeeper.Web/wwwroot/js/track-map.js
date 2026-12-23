(function () {
    const SVG_NS = 'http://www.w3.org/2000/svg';
    const EARTH_RADIUS_KM = 6371.0088;
    const PROFILE_HEIGHT = 220;
    const MARGIN = { top: 12, right: 12, bottom: 28, left: 52 };

    const mapContainer = document.getElementById('track-map');
    if (!mapContainer) {
        return;
    }

    const profileContainer = document.getElementById('track-profile');
    const map = L.map(mapContainer);

    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 18,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    }).addTo(map);

    fetch(mapContainer.dataset.pointsUrl)
        .then(response => {
            if (!response.ok) {
                throw new Error('Route request failed');
            }
            return response.json();
        })
        .then(points => {
            drawRoute(points);

            try {
                drawProfile(points);
            } catch (error) {
                console.error(error);
                showProfileMessage('The elevation profile could not be drawn.');
            }

            if (window.TrailKeeper && window.TrailKeeper.enableRoutePosition) {
                const totalKm = profileContainer ? Number(profileContainer.dataset.distanceKm) : 0;
                window.TrailKeeper.enableRoutePosition(map, points, totalKm);
            }
        })
        .catch(error => {
            console.error(error);
            mapContainer.innerHTML = '<p class="text-muted p-3 mb-0">The route could not be loaded.</p>';
        });

    function drawRoute(points) {
        const latLngs = points.map(point => [point[0], point[1]]);
        const route = L.polyline(latLngs, { color: '#d9480f', weight: 4 }).addTo(map);

        L.circleMarker(latLngs[0], { radius: 7, color: '#2b8a3e', fillOpacity: 1 })
            .bindTooltip('Start')
            .addTo(map);

        L.circleMarker(latLngs[latLngs.length - 1], { radius: 7, color: '#c92a2a', fillOpacity: 1 })
            .bindTooltip('Finish')
            .addTo(map);

        map.fitBounds(route.getBounds(), { padding: [20, 20] });
    }

    function drawProfile(points) {
        if (!profileContainer) {
            return;
        }

        const totalKm = Number(profileContainer.dataset.distanceKm);
        const samples = buildSamples(points, totalKm);

        if (samples.length < 2) {
            showProfileMessage('This route has no elevation data.');
            return;
        }

        let hoverMarker = null;
        const hooks = {
            onHover(sample) {
                if (hoverMarker) {
                    hoverMarker.setLatLng(sample.latLng);
                    return;
                }

                hoverMarker = L.circleMarker(sample.latLng, {
                    radius: 7,
                    color: '#ffffff',
                    weight: 2,
                    fillColor: '#1c7ed6',
                    fillOpacity: 1
                }).addTo(map);
            },
            onLeave() {
                if (hoverMarker) {
                    hoverMarker.remove();
                    hoverMarker = null;
                }
            }
        };

        let renderedWidth = 0;
        let chart = null;
        let positionKm = null;

        const render = () => {
            const width = Math.max(profileContainer.clientWidth, 280);
            if (width === renderedWidth) {
                return;
            }

            renderedWidth = width;
            chart = renderProfile(profileContainer, samples, width, hooks);
            chart.setPosition(positionKm);
        };

        render();
        window.addEventListener('resize', render);

        // Lets route-position.js mark the hiker on the profile; kept across redraws on resize.
        window.TrailKeeper = window.TrailKeeper || {};
        window.TrailKeeper.profilePosition = {
            show(distanceKm) {
                positionKm = distanceKm;
                chart?.setPosition(positionKm);
            },
            hide() {
                positionKm = null;
                chart?.setPosition(null);
            }
        };
    }

    function showProfileMessage(message) {
        if (profileContainer) {
            profileContainer.innerHTML = `<p class="text-muted mb-0">${message}</p>`;
        }
    }

    // Cumulative distance for every point, scaled so the last one matches the stored route length.
    function buildSamples(points, totalKm) {
        let cumulative = 0;

        const all = points.map((point, index) => {
            if (index > 0) {
                cumulative += haversineKm(points[index - 1], point);
            }

            return {
                distance: cumulative,
                elevation: point[2],
                latLng: [point[0], point[1]]
            };
        });

        const scale = cumulative > 0 && totalKm > 0 ? totalKm / cumulative : 1;

        return all
            .filter(sample => typeof sample.elevation === 'number')
            .map(sample => ({ ...sample, distance: sample.distance * scale }));
    }

    function haversineKm(from, to) {
        const toRadians = Math.PI / 180;
        const dLat = (to[0] - from[0]) * toRadians;
        const dLon = (to[1] - from[1]) * toRadians;

        const a = Math.sin(dLat / 2) ** 2
            + Math.cos(from[0] * toRadians) * Math.cos(to[0] * toRadians) * Math.sin(dLon / 2) ** 2;

        return 2 * EARTH_RADIUS_KM * Math.asin(Math.sqrt(a));
    }

    function renderProfile(container, samples, width, hooks) {
        const plotWidth = width - MARGIN.left - MARGIN.right;
        const plotHeight = PROFILE_HEIGHT - MARGIN.top - MARGIN.bottom;

        const totalDistance = samples[samples.length - 1].distance;
        const elevations = samples.map(sample => sample.elevation);
        const minElevation = Math.min(...elevations);
        const maxElevation = Math.max(...elevations);

        const yStep = niceStep(Math.max(maxElevation - minElevation, 10) / 4);
        const yMin = Math.floor(minElevation / yStep) * yStep;
        const yMax = Math.max(Math.ceil(maxElevation / yStep) * yStep, yMin + yStep);

        const x = distance => MARGIN.left + (totalDistance > 0 ? distance / totalDistance : 0) * plotWidth;
        const y = elevation => MARGIN.top + (1 - (elevation - yMin) / (yMax - yMin)) * plotHeight;

        const svg = svgElement('svg', {
            width,
            height: PROFILE_HEIGHT,
            viewBox: `0 0 ${width} ${PROFILE_HEIGHT}`,
            role: 'img',
            'aria-label': 'Elevation profile'
        });

        for (let i = 0; yMin + i * yStep <= yMax + 1e-9; i++) {
            const value = yMin + i * yStep;

            svg.append(svgElement('line', {
                class: 'profile-grid',
                x1: MARGIN.left,
                x2: width - MARGIN.right,
                y1: y(value),
                y2: y(value)
            }));

            svg.append(svgText(`${Math.round(value)} m`, {
                x: MARGIN.left - 6,
                y: y(value) + 4,
                'text-anchor': 'end'
            }));
        }

        const xStep = niceStep(Math.max(totalDistance, 0.1) / 5);
        for (let i = 0; i * xStep <= totalDistance + 1e-9; i++) {
            svg.append(svgText(`${+(i * xStep).toFixed(1)} km`, {
                x: x(i * xStep),
                y: PROFILE_HEIGHT - 8,
                'text-anchor': 'middle'
            }));
        }

        const line = samples
            .map((sample, index) => `${index === 0 ? 'M' : 'L'}${x(sample.distance).toFixed(1)},${y(sample.elevation).toFixed(1)}`)
            .join(' ');

        const baseline = y(yMin).toFixed(1);
        const area = `${line} L${x(totalDistance).toFixed(1)},${baseline} L${x(0).toFixed(1)},${baseline} Z`;

        svg.append(
            svgElement('path', { class: 'profile-area', d: area }),
            svgElement('path', { class: 'profile-line', d: line }));

        // The hiker's position, drawn below the hover cursor so the cursor stays usable.
        const position = svgElement('g', { visibility: 'hidden' });
        const positionLine = svgElement('line', {
            class: 'profile-position-line',
            y1: MARGIN.top,
            y2: MARGIN.top + plotHeight
        });
        const positionDot = svgElement('circle', { class: 'profile-position-dot', r: 6 });
        const positionLabel = svgText('You', { class: 'profile-tooltip', y: MARGIN.top + plotHeight - 6 });
        position.append(positionLine, positionDot, positionLabel);
        svg.append(position);

        const cursor = svgElement('g', { visibility: 'hidden' });
        const cursorLine = svgElement('line', {
            class: 'profile-cursor',
            y1: MARGIN.top,
            y2: MARGIN.top + plotHeight
        });
        const cursorDot = svgElement('circle', { class: 'profile-dot', r: 5 });
        const cursorLabel = svgElement('text', { class: 'profile-tooltip', y: MARGIN.top + 12 });
        cursor.append(cursorLine, cursorDot, cursorLabel);
        svg.append(cursor);

        const overlay = svgElement('rect', {
            x: MARGIN.left,
            y: MARGIN.top,
            width: plotWidth,
            height: plotHeight,
            fill: 'transparent'
        });
        svg.append(overlay);

        overlay.addEventListener('pointermove', event => {
            const bounds = svg.getBoundingClientRect();
            const ratio = Math.min(Math.max((event.clientX - bounds.left - MARGIN.left) / plotWidth, 0), 1);
            const sample = nearestSample(samples, ratio * totalDistance);

            const px = x(sample.distance);
            cursorLine.setAttribute('x1', px);
            cursorLine.setAttribute('x2', px);
            cursorDot.setAttribute('cx', px);
            cursorDot.setAttribute('cy', y(sample.elevation));

            const alignRight = px > width / 2;
            cursorLabel.setAttribute('x', alignRight ? px - 8 : px + 8);
            cursorLabel.setAttribute('text-anchor', alignRight ? 'end' : 'start');
            cursorLabel.textContent = `${sample.distance.toFixed(1)} km · ${Math.round(sample.elevation)} m`;

            cursor.setAttribute('visibility', 'visible');
            hooks.onHover(sample);
        });

        overlay.addEventListener('pointerleave', () => {
            cursor.setAttribute('visibility', 'hidden');
            hooks.onLeave();
        });

        container.replaceChildren(svg);

        return {
            setPosition(distanceKm) {
                if (distanceKm === null || distanceKm === undefined) {
                    position.setAttribute('visibility', 'hidden');
                    return;
                }

                const sample = nearestSample(samples, Math.min(Math.max(distanceKm, 0), totalDistance));
                const px = x(sample.distance);
                const alignRight = px > width / 2;

                positionLine.setAttribute('x1', px);
                positionLine.setAttribute('x2', px);
                positionDot.setAttribute('cx', px);
                positionDot.setAttribute('cy', y(sample.elevation));
                positionLabel.setAttribute('x', alignRight ? px - 8 : px + 8);
                positionLabel.setAttribute('text-anchor', alignRight ? 'end' : 'start');
                position.setAttribute('visibility', 'visible');
            }
        };
    }

    function nearestSample(samples, distance) {
        let low = 0;
        let high = samples.length - 1;

        while (high - low > 1) {
            const middle = (low + high) >> 1;
            if (samples[middle].distance < distance) {
                low = middle;
            } else {
                high = middle;
            }
        }

        return Math.abs(samples[low].distance - distance) <= Math.abs(samples[high].distance - distance)
            ? samples[low]
            : samples[high];
    }

    // Rounds a raw step up to 1, 2 or 5 times a power of ten, so axis labels are readable.
    function niceStep(rawStep) {
        const magnitude = Math.pow(10, Math.floor(Math.log10(rawStep)));
        const normalized = rawStep / magnitude;
        const factor = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;

        return factor * magnitude;
    }

    function svgElement(name, attributes) {
        const element = document.createElementNS(SVG_NS, name);

        for (const [key, value] of Object.entries(attributes)) {
            element.setAttribute(key, value);
        }

        return element;
    }

    function svgText(text, attributes) {
        const element = svgElement('text', attributes);
        element.textContent = text;

        return element;
    }
})();
