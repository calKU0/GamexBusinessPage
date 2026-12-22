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

    var schedule = common.createSchedule({
        hours: JSON.parse(root.dataset.hours),
        firstDay: new Date(root.dataset.firstDay + "T00:00:00"),
        lastDay: new Date(root.dataset.lastDay + "T00:00:00")
    });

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
    var period = null;
    var checkNumber = 0;

    /* ------------------------------------------------------------ calendar */

    var render = function () {
        if (!calendar) return;
        calendar.removeAllEventSources();
        calendar.addEventSource(schedule.events(calendar.view, period));
    };

    var load = async function () {
        if (!calendar || !machineSelect.value) return;
        try {
            if (await schedule.load(machineSelect.value, calendar.view)) render();
        } catch (error) {
            calendar.removeAllEventSources();
            showProblem("Nie udało się wczytać terminów. " + error.message);
        }
    };

    var createCalendar = function () {
        var isNarrow = window.matchMedia("(max-width: 575.98px)");

        calendar = new FullCalendar.Calendar(byId("booking-calendar"), Object.assign({}, schedule.calendarOptions, {
            initialDate: root.dataset.firstDay,
            headerToolbar: { left: "prev,next today", center: "title", right: "dayGridMonth,timeGridWeek,timeGridDay" },
            navLinkDayClick: "timeGridDay",
            allDaySlot: false,
            slotMinTime: { hours: Number(root.dataset.openingHour) },
            slotMaxTime: { hours: Number(root.dataset.closingHour) },
            slotDuration: "01:00:00",
            slotLabelFormat: { hour: "numeric", minute: "2-digit" },
            views: {
                timeGridWeek: { dayHeaderFormat: { weekday: "short", day: "numeric", month: isNarrow.matches ? undefined : "numeric" } },
                timeGridDay: { dayHeaderFormat: { weekday: "long", day: "numeric", month: "long" } }
            },
            selectMirror: true,
            select: function (info) {
                setPeriod(schedule.toPeriod(info.start, info.end, info.allDay));
                calendar.unselect();
            },
            /* Runs for a tap too, which FullCalendar does not treat as a selection,
               and for days that cannot be selected, to say why. */
            dateClick: function (info) {
                var day = common.atHour(info.date, 0);
                var state = schedule.dayState(day);

                if (info.allDay && state === "partial") {
                    calendar.changeView("timeGridDay", day);
                    return;
                }
                if (state === "closed") {
                    availability.className = "col-12 booking-availability is-taken";
                    availability.textContent = schedule.closedReason(day);
                    return;
                }

                var candidate = info.allDay
                    ? schedule.toPeriod(day, common.addDays(day, 1), true)
                    : { start: info.date, end: new Date(info.date.getTime() + 3600000) };
                if (!schedule.isWithinHours(candidate)) {
                    var hours = schedule.hoursOn(day);
                    availability.className = "col-12 booking-availability is-taken";
                    availability.textContent = "W tym dniu pracujemy od " + hours.opens + ":00 do " + hours.closes + ":00.";
                    return;
                }
                if (schedule.isSelectable(candidate)) setPeriod(candidate);
            },
            datesSet: load
        }));
        calendar.render();
    };

    /* -------------------------------------------------------------- period */

    /* Leaves only the working hours of the chosen days, which differ on Saturday. */
    var limitHours = function () {
        var limit = function (select, date, isAllowed, fallback) {
            var hours = date.value ? schedule.hoursOn(new Date(date.value + "T00:00:00")) : null;
            Array.from(select.options).forEach(function (option) {
                option.disabled = Boolean(hours) && !isAllowed(Number(option.value), hours);
            });
            if (hours && !isAllowed(Number(select.value), hours)) select.value = String(hours[fallback]);
        };
        limit(startHour, startDate, function (hour, hours) { return hour >= hours.opens && hour < hours.closes; }, "opens");
        limit(endHour, endDate, function (hour, hours) { return hour > hours.opens && hour <= hours.closes; }, "closes");
    };

    var setPeriod = function (value) {
        period = value;
        startDate.value = common.toDate(value.start);
        startHour.value = String(value.start.getHours());
        endDate.value = common.toDate(value.end);
        endHour.value = String(value.end.getHours());
        limitHours();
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
            var taken = await schedule.fetchBusy(machineSelect.value, period.start, period.end);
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
            limitHours();
            period = readPeriod();
            if (calendar && period && field === startDate) calendar.gotoDate(period.start);
            render();
            checkPeriod();
        });
    });

    /* ------------------------------------------------------------- machine */

    /* The calendar on a machine's page links here with the days picked there: "od"
       and "do" for whole days, "od" alone for a day that is only partly free. */
    var openRequested = function (from, to) {
        var start = new Date(from + "T00:00:00");
        var end = new Date(to + "T00:00:00");
        if (isNaN(start) || schedule.dayState(start) === "closed") return;

        if (isNaN(end)) {
            calendar.changeView("timeGridDay", start);
        } else if (end >= start && schedule.dayState(end) !== "closed") {
            setPeriod(schedule.toPeriod(start, common.addDays(end, 1), true));
        }
        // Not smooth: the page is still loading, which can cut the animation short.
        root.scrollIntoView({ behavior: "instant" });
    };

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
            if (error.formToken) byId("booking-form-token").value = error.formToken;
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

    var requested = new URLSearchParams(location.search);
    showMachine();
    if (calendar) openRequested(requested.get("od"), requested.get("do"));
})();
