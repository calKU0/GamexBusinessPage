/* Public booking page: the availability calendar and the form next to it.
   The two are views of one thing, the chosen period, so both go through
   setPeriod(). The form works without the calendar, for keyboard users and for
   small screens. The server checks everything again; checks here only save the
   visitor a round trip. */
(function () {
    "use strict";

    var root = document.getElementById("booking");
    if (!root || !window.FullCalendar) return;

    var common = window.GamexBooking;
    var byId = function (id) { return document.getElementById(id); };

    var openingHour = Number(root.dataset.openingHour);
    var closingHour = Number(root.dataset.closingHour);
    var closedDay = Number(root.dataset.closedDay);
    var firstDay = new Date(root.dataset.firstDay + "T00:00:00");
    var lastDay = new Date(root.dataset.lastDay + "T00:00:00");

    var machineSelect = byId("booking-machine");
    var machineLink = byId("booking-machine-link");
    var form = byId("booking-form");
    var submit = byId("booking-submit");
    var problem = byId("booking-problem");
    var availability = byId("booking-availability");
    var startDate = byId("booking-start-date");
    var startHour = byId("booking-start-hour");
    var endDate = byId("booking-end-date");
    var endHour = byId("booking-end-hour");

    var calendar = null;
    var busy = [];
    var period = null;
    var loadNumber = 0;
    var checkNumber = 0;

    /* ---------------------------------------------------------------- days */

    var isClosed = function (day) {
        return day.getDay() === closedDay || day < firstDay || day > lastDay;
    };

    var busyWithin = function (start, end) {
        return busy.filter(function (item) { return common.overlaps(item.start, item.end, start, end); });
    };

    /* Free stretches of one working day, in order. */
    var freeWithin = function (day) {
        var cursor = common.atHour(day, openingHour);
        var closing = common.atHour(day, closingHour);
        var free = [];

        busyWithin(cursor, closing).forEach(function (item) {
            if (item.start > cursor) free.push({ start: cursor, end: item.start });
            if (item.end > cursor) cursor = item.end;
        });
        if (cursor < closing) free.push({ start: cursor, end: closing });
        return free;
    };

    var dayState = function (day) {
        if (isClosed(day)) return "closed";
        var free = freeWithin(day);
        if (free.length === 0) return "busy";
        return free.length === 1 && free[0].end - free[0].start === (closingHour - openingHour) * 3600000 ? "free" : "partial";
    };

    /* ------------------------------------------------------------ calendar */

    var stateTitles = { free: "Wolne", partial: "Część dnia", busy: "Zajęte" };

    var background = function (state, start, end, allDay) {
        return {
            start: start,
            end: end,
            allDay: allDay,
            display: "background",
            title: stateTitles[state],
            classNames: ["booking-slot", "booking-slot--" + state]
        };
    };

    var buildEvents = function (view) {
        var events = [];
        var isMonth = view.type === "dayGridMonth";

        for (var day = new Date(view.activeStart); day < view.activeEnd; day = common.addDays(day, 1)) {
            if (isClosed(day)) continue;

            if (isMonth) {
                var slot = background(dayState(day), day, common.addDays(day, 1), true);
                // The bar with the chosen period takes the place of the day's label.
                if (period && common.overlaps(period.start, period.end, day, common.addDays(day, 1))) slot.title = "";
                events.push(slot);
                continue;
            }

            var opening = common.atHour(day, openingHour);
            var closing = common.atHour(day, closingHour);
            freeWithin(day).forEach(function (item) {
                events.push(background("free", item.start, item.end, false));
            });
            busyWithin(opening, closing).forEach(function (item) {
                events.push(background("busy", new Date(Math.max(item.start, opening)), new Date(Math.min(item.end, closing)), false));
            });
        }

        if (period) {
            events.push(isMonth
                ? {
                    start: common.toDate(period.start),
                    end: common.toDate(common.addDays(period.end, 1)),
                    allDay: true,
                    title: "Twój termin",
                    classNames: ["booking-selected"]
                }
                : { start: period.start, end: period.end, title: "Twój termin", classNames: ["booking-selected"] });
        }

        return events;
    };

    var render = function () {
        if (!calendar) return;
        calendar.removeAllEventSources();
        calendar.addEventSource(buildEvents(calendar.view));
    };

    var load = async function () {
        if (!calendar || !machineSelect.value) return;
        var number = ++loadNumber;
        var view = calendar.view;

        try {
            var items = await common.request(availabilityUrl(view.activeStart, view.activeEnd));
            // A slower answer for the previous machine or month must not win.
            if (number !== loadNumber) return;
            busy = items.map(function (item) {
                return { start: new Date(item.startsAt), end: new Date(item.endsAt) };
            });
            render();
        } catch (error) {
            if (number !== loadNumber) return;
            calendar.removeAllEventSources();
            busy = [];
            showProblem("Nie udało się wczytać terminów. " + error.message);
        }
    };

    var availabilityUrl = function (start, end) {
        return "/api/machines/" + encodeURIComponent(machineSelect.value) + "/availability?from="
            + common.toDateTime(start) + "&to=" + common.toDateTime(end);
    };

    /* A selection in the month view covers whole days, elsewhere exact hours. */
    var toPeriod = function (start, end, allDay) {
        return allDay
            ? { start: common.atHour(start, openingHour), end: common.atHour(common.addDays(end, -1), closingHour) }
            : { start: start, end: end };
    };

    var isSelectable = function (candidate) {
        return !isClosed(common.atHour(candidate.start, 0))
            && !isClosed(common.atHour(candidate.end, 0))
            && busyWithin(candidate.start, candidate.end).length === 0;
    };

    var createCalendar = function () {
        var isNarrow = window.matchMedia("(max-width: 575.98px)");

        calendar = new FullCalendar.Calendar(byId("booking-calendar"), {
            locale: "pl",
            initialView: "dayGridMonth",
            initialDate: period ? period.start : firstDay,
            headerToolbar: { left: "prev,next today", center: "title", right: "dayGridMonth,timeGridWeek,timeGridDay" },
            validRange: function (now) {
                return { start: new Date(now.getFullYear(), now.getMonth(), 1), end: common.addDays(lastDay, 1) };
            },
            height: "auto",
            fixedWeekCount: false,
            navLinks: true,
            navLinkDayClick: "timeGridDay",
            allDaySlot: false,
            slotMinTime: { hours: openingHour },
            slotMaxTime: { hours: closingHour },
            slotDuration: "01:00:00",
            slotLabelFormat: { hour: "numeric", minute: "2-digit" },
            dayHeaderFormat: { weekday: "short" },
            views: {
                timeGridWeek: { dayHeaderFormat: { weekday: "short", day: "numeric", month: isNarrow.matches ? undefined : "numeric" } },
                timeGridDay: { dayHeaderFormat: { weekday: "long", day: "numeric", month: "long" } }
            },
            buttonHints: { prev: "Poprzedni okres", next: "Następny okres" },
            selectable: true,
            selectMirror: true,
            longPressDelay: 350,
            selectAllow: function (info) {
                return isSelectable(toPeriod(info.start, info.end, info.allDay));
            },
            select: function (info) {
                setPeriod(toPeriod(info.start, info.end, info.allDay));
                calendar.unselect();
            },
            /* Runs for a tap too, which FullCalendar does not treat as a selection,
               and for days that cannot be selected, to say why. */
            dateClick: function (info) {
                var day = common.atHour(info.date, 0);
                var state = dayState(day);

                if (info.allDay && state === "partial") {
                    calendar.changeView("timeGridDay", day);
                    return;
                }
                if (state === "closed") {
                    availability.className = "col-12 booking-availability is-taken";
                    availability.textContent = day.getDay() === closedDay
                        ? "W niedzielę nie wydajemy ani nie odbieramy maszyn."
                        : day < firstDay
                            ? "Przez stronę rezerwujesz najwcześniej na jutro. Na dziś zadzwoń: 601 450 146."
                            : "Tak daleko kalendarz jeszcze nie jest otwarty.";
                    return;
                }

                var candidate = info.allDay
                    ? toPeriod(day, common.addDays(day, 1), true)
                    : { start: info.date, end: new Date(info.date.getTime() + 3600000) };
                if (isSelectable(candidate)) setPeriod(candidate);
            },
            datesSet: load
        });
        calendar.render();
    };

    /* -------------------------------------------------------------- period */

    var setPeriod = function (value) {
        period = value;
        startDate.value = common.toDate(value.start);
        startHour.value = String(value.start.getHours());
        endDate.value = common.toDate(value.end);
        endHour.value = String(value.end.getHours());
        endDate.min = startDate.value;
        // Switching to the week or day view then opens on the chosen period.
        calendar.gotoDate(value.start);
        render();
        checkPeriod();
    };

    var readPeriod = function () {
        if (!startDate.value || !endDate.value) return null;
        return {
            start: common.atHour(new Date(startDate.value + "T00:00:00"), Number(startHour.value)),
            end: common.atHour(new Date(endDate.value + "T00:00:00"), Number(endHour.value))
        };
    };

    /* The form can name dates the calendar is not showing, so this asks the server
       about exactly the chosen period. */
    var checkPeriod = async function () {
        var number = ++checkNumber;
        availability.textContent = "";
        availability.className = "col-12 booking-availability";
        common.showErrors(form, {});
        if (!period || !machineSelect.value || period.end <= period.start) return;

        try {
            var taken = await common.request(availabilityUrl(period.start, period.end));
            if (number !== checkNumber) return;
            availability.textContent = taken.length > 0
                ? "W tym terminie maszyna jest zajęta. Wybierz inny."
                : "Ten termin jest wolny.";
            availability.classList.add(taken.length > 0 ? "is-taken" : "is-free");
        } catch (error) {
            // Not worth bothering anyone: sending the form checks it again.
        }
    };

    [startDate, startHour, endDate, endHour].forEach(function (field) {
        field.addEventListener("change", function () {
            if (field === startDate && startDate.value) {
                endDate.min = startDate.value;
                if (!endDate.value || endDate.value < startDate.value) endDate.value = startDate.value;
            }
            period = readPeriod();
            if (calendar && period && field === startDate) calendar.gotoDate(period.start);
            render();
            checkPeriod();
        });
    });

    /* ------------------------------------------------------------- machine */

    var showMachine = function () {
        var option = machineSelect.selectedOptions[0];
        var slug = option && option.dataset.slug;

        byId("booking-empty").hidden = Boolean(slug);
        byId("booking-calendar-area").hidden = !slug;
        machineLink.hidden = !slug;
        problem.hidden = true;
        if (!slug) return;

        machineLink.href = "/oferta/wypozyczenie-maszyn/" + slug;
        history.replaceState(null, "", "?maszyna=" + encodeURIComponent(slug));

        if (calendar) {
            load();
        } else {
            createCalendar();
        }
        checkPeriod();
    };

    machineSelect.addEventListener("change", showMachine);

    /* Someone may have booked while this tab was in the background. */
    document.addEventListener("visibilitychange", function () {
        if (!document.hidden) load();
    });

    /* ---------------------------------------------------------------- send */

    var showProblem = function (message) {
        problem.textContent = message;
        problem.hidden = !message;
    };

    form.addEventListener("submit", async function (event) {
        event.preventDefault();
        showProblem("");

        if (!machineSelect.value) {
            showProblem("Najpierw wybierz maszynę.");
            machineSelect.focus();
            return;
        }

        var body = Object.fromEntries(new FormData(form));
        body.machineId = Number(machineSelect.value);
        body.startsAt = startDate.value ? common.toDateTime(common.atHour(new Date(startDate.value + "T00:00:00"), Number(startHour.value))) : null;
        body.endsAt = endDate.value ? common.toDateTime(common.atHour(new Date(endDate.value + "T00:00:00"), Number(endHour.value))) : null;

        submit.disabled = true;
        submit.textContent = "Wysyłanie…";

        try {
            var created = await common.request("/api/bookings", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify(body)
            });

            byId("booking-reference").textContent = created.reference;
            byId("booking-manage").href = created.manageUrl;
            form.hidden = true;
            byId("booking-success").hidden = false;
            byId("booking-success").focus();
            period = null;
            load();
        } catch (error) {
            var allPlaced = common.showErrors(form, error.errors || {});
            if (error.status !== 400 || !allPlaced || Object.keys(error.errors).length === 0) {
                showProblem((error.errors && error.errors.machineId) || error.message);
            }
            if (error.status === 409) {
                load();
                checkPeriod();
            }
        } finally {
            submit.disabled = false;
            submit.textContent = "Zarezerwuj";
        }
    });

    /* Keeps the contact details: the next machine usually goes to the same site. */
    byId("booking-again").addEventListener("click", function () {
        byId("booking-success").hidden = true;
        form.hidden = false;
        startDate.value = "";
        endDate.value = "";
        byId("booking-note").value = "";
        availability.textContent = "";
        machineSelect.focus();
    });

    showMachine();
})();
