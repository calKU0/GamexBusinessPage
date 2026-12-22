/* Helpers shared by the public booking page and the admin panel. */
window.GamexBooking = (function () {
    "use strict";

    var pad = function (value) { return String(value).padStart(2, "0"); };

    /* The API works in Polish wall-clock time without an offset. Date.toISOString
       would convert to UTC, so the parts are written out by hand. */
    var toDate = function (date) {
        return date.getFullYear() + "-" + pad(date.getMonth() + 1) + "-" + pad(date.getDate());
    };

    var toDateTime = function (date) {
        return toDate(date) + "T" + pad(date.getHours()) + ":" + pad(date.getMinutes()) + ":00";
    };

    var addDays = function (date, days) {
        var result = new Date(date);
        result.setDate(result.getDate() + days);
        return result;
    };

    var atHour = function (date, hour) {
        return new Date(date.getFullYear(), date.getMonth(), date.getDate(), hour);
    };

    /* Midnight of the current day in Poland, wherever the visitor is. */
    var polishToday = function () {
        return new Date(new Intl.DateTimeFormat("sv-SE", { timeZone: "Europe/Warsaw" }).format(new Date()) + "T00:00:00");
    };

    var overlaps = function (startA, endA, startB, endB) {
        return startA < endB && startB < endA;
    };

    var defaultMessages = {
        401: "Sesja wygasła. Zaloguj się ponownie.",
        429: "Za dużo prób w krótkim czasie. Odczekaj kwadrans albo zadzwoń: 601 450 146."
    };

    /* Resolves with the parsed body, rejects with
       { status, message, errors, formToken }. */
    var request = async function (url, options) {
        var response;
        try {
            response = await fetch(url, options);
        } catch (error) {
            throw { status: 0, message: "Brak połączenia z serwerem. Sprawdź internet i spróbuj ponownie.", errors: {} };
        }

        var isJson = (response.headers.get("content-type") || "").includes("json");
        var body = isJson ? await response.json() : null;
        if (response.ok) return body;

        var errors = {};
        Object.entries((body && body.errors) || {}).forEach(function (entry) {
            errors[entry[0]] = entry[1][0];
        });
        throw {
            status: response.status,
            message: (body && body.detail) || defaultMessages[response.status] || "Coś poszło nie tak. Spróbuj ponownie za chwilę.",
            errors: errors,
            formToken: body && body.formToken
        };
    };

    /* Writes messages into the [data-error] elements of a form and marks the
       fields they describe. Returns whether every message found its place. */
    var showErrors = function (form, errors) {
        form.querySelectorAll("[data-error]").forEach(function (element) {
            var message = errors[element.dataset.error] || "";
            element.textContent = message;
            form.querySelectorAll('[aria-describedby="' + element.id + '"]').forEach(function (field) {
                if (message) {
                    field.setAttribute("aria-invalid", "true");
                } else {
                    field.removeAttribute("aria-invalid");
                }
            });
        });

        var firstInvalid = form.querySelector('[aria-invalid="true"]');
        if (firstInvalid) firstInvalid.focus();

        return Object.keys(errors).every(function (name) {
            return form.querySelector('[data-error="' + name + '"]');
        });
    };

    return {
        toDate: toDate,
        toDateTime: toDateTime,
        addDays: addDays,
        atHour: atHour,
        overlaps: overlaps,
        polishToday: polishToday,
        request: request,
        showErrors: showErrors
    };
})();
