/* Availability calendar on a machine's page. Picking days only prepares the link
   to the booking page, where the form is. Without this script the link still
   works, just with no dates in it. */
(function () {
    "use strict";

    var root = document.getElementById("machine-booking");
    if (!root || !window.FullCalendar) return;

    var common = window.GamexBooking;
    var message = document.getElementById("machine-booking-message");
    var link = document.getElementById("machine-booking-link");
    var linkText = link.querySelector("span");
    var baseUrl = link.href;
    var dayFormat = new Intl.DateTimeFormat("pl-PL", { weekday: "short", day: "numeric", month: "long" });

    // The page is cached for an hour, so "today" cannot come from the server.
    var today = common.polishToday();
    var schedule = common.createSchedule({
        openingHour: Number(root.dataset.openingHour),
        closingHour: Number(root.dataset.closingHour),
        closedDay: Number(root.dataset.closedDay),
        firstDay: common.addDays(today, 1),
        lastDay: common.addDays(today, Number(root.dataset.horizonDays))
    });
    var period = null;

    var render = function () {
        calendar.removeAllEventSources();
        calendar.addEventSource(schedule.events(calendar.view, period));
    };

    var load = async function () {
        try {
            if (await schedule.load(root.dataset.machineId, calendar.view)) render();
        } catch (error) {
            calendar.removeAllEventSources();
            message.textContent = "Nie udało się wczytać terminów. Zadzwoń: 601 450 146.";
        }
    };

    var show = function (value, text, action, query) {
        period = value;
        message.textContent = text;
        linkText.textContent = action;
        link.href = baseUrl + query;
        render();
    };

    var choosePeriod = function (value) {
        var from = common.toDate(value.start);
        var to = common.toDate(value.end);
        show(value,
            from === to ? "Wybrano: " + dayFormat.format(value.start) : "Wybrano: " + dayFormat.format(value.start) + " – " + dayFormat.format(value.end),
            "Zarezerwuj ten termin",
            "&od=" + from + "&do=" + to);
    };

    var chooseDay = function (date) {
        var day = common.atHour(date, 0);
        var state = schedule.dayState(day);

        if (state === "free") {
            choosePeriod(schedule.toPeriod(day, common.addDays(day, 1), true));
        } else if (state === "partial") {
            show(null, dayFormat.format(day) + ": wolna jest część dnia.", "Wybierz godziny", "&od=" + common.toDate(day));
        } else {
            show(null, state === "busy" ? dayFormat.format(day) + ": maszyna jest zajęta." : schedule.closedReason(day), "Zarezerwuj termin", "");
        }
    };

    var calendar = new FullCalendar.Calendar(document.getElementById("machine-calendar"), Object.assign({}, schedule.calendarOptions, {
        initialDate: common.addDays(today, 1),
        headerToolbar: { left: "prev", center: "title", right: "next" },
        // The day numbers are links, which is how a keyboard reaches the days.
        navLinkDayClick: chooseDay,
        navLinkHint: "Wybierz: $0",
        select: function (info) {
            choosePeriod(schedule.toPeriod(info.start, info.end, info.allDay));
            calendar.unselect();
        },
        dateClick: function (info) { chooseDay(info.date); },
        datesSet: load
    }));
    calendar.render();

    /* Someone may have booked while this tab was in the background. */
    document.addEventListener("visibilitychange", function () {
        if (!document.hidden) load();
    });
})();
