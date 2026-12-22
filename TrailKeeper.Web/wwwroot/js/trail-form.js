(function () {
    const length = document.getElementById('LengthKm');
    const ascent = document.getElementById('ElevationGainM');
    const duration = document.getElementById('DurationHours');
    const suggestion = document.getElementById('duration-suggestion');

    if (!length || !ascent || !duration || !suggestion) {
        return;
    }

    const label = suggestion.querySelector('[data-estimate]');
    const useButton = suggestion.querySelector('[data-use-estimate]');
    let estimate = null;

    // Naismith's rule, as in HikingTime.cs: 5 km per hour plus one hour per 600 m of ascent.
    function update() {
        const km = parseNumber(length.value);
        const metres = Math.max(parseNumber(ascent.value) || 0, 0);

        if (!km || km <= 0) {
            suggestion.hidden = true;
            estimate = null;
            return;
        }

        const minutes = Math.round((km / 5 + metres / 600) * 12) * 5;
        estimate = minutes / 60;

        label.textContent = format(minutes);
        suggestion.hidden = false;
    }

    function parseNumber(text) {
        const value = parseFloat(String(text).replace(',', '.'));
        return Number.isFinite(value) ? value : null;
    }

    function format(totalMinutes) {
        const h = Math.floor(totalMinutes / 60);
        const m = totalMinutes % 60;

        if (m === 0) {
            return `${h} h`;
        }

        return h === 0 ? `${m} min` : `${h} h ${m} min`;
    }

    useButton.addEventListener('click', () => {
        if (estimate !== null) {
            // The form takes hours with one decimal, e.g. 4.7.
            duration.value = estimate.toFixed(1);
            duration.dispatchEvent(new Event('change'));
        }
    });

    length.addEventListener('input', update);
    ascent.addEventListener('input', update);
    update();
})();