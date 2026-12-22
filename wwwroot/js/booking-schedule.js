/* Which days of one machine are free: the rules and the taken periods behind both
   calendars, on the booking page and on the machine's own page. */
window.GamexBooking.createSchedule = function (rules) {
    "use strict";

    var common = window.GamexBooking;
    var busy = [];
    var loadNumber = 0;

    var titles = { free: "Wolne", partial: "Część dnia", busy: "Zajęte" };

    /* { opens, closes } of a day, or null when the office is closed that day. */
    var hoursOn = function (day) {
        var hours = rules.hours[day.getDay()];
        return hours && { opens: hours[0], closes: hours[1] };
    };

    /* Working hours of a day as dates; empty on a closed day. */
    var workingTime = function (day) {
        var hours = hoursOn(day) || { opens: 0, closes: 0 };
        return { start: common.atHour(day, hours.opens), end: common.atHour(day, hours.closes) };
    };

    var isClosed = function (day) {
        return !hoursOn(day) || day < rules.firstDay || day > rules.lastDay;
    };

    var closedReason = function (day) {
        if (!hoursOn(day)) return "W niedzielę nie wydajemy ani nie odbieramy maszyn.";
        return day < rules.firstDay
            ? "Przez stronę rezerwujesz najwcześniej na jutro. Na dziś zadzwoń: 601 450 146."
            : "Tak daleko kalendarz jeszcze nie jest otwarty.";
    };

    var busyWithin = function (start, end) {
        return busy.filter(function (item) { return common.overlaps(item.start, item.end, start, end); });
    };

    /* Free stretches of one working day, in order. */
    var freeWithin = function (day) {
        var cursor = workingTime(day).start;
        var closing = workingTime(day).end;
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
        var whole = workingTime(day);
        return free.length === 1 && free[0].end - free[0].start === whole.end - whole.start ? "free" : "partial";
    };

    /* A selection in the month view covers whole days, elsewhere exact hours. */
    var toPeriod = function (start, end, allDay) {
        return allDay
            ? { start: workingTime(start).start, end: workingTime(common.addDays(end, -1)).end }
            : { start: start, end: end };
    };

    /* Saturday is shorter, so the week view shows hours that cannot be booked on it. */
    var isWithinHours = function (period) {
        var first = workingTime(period.start);
        var last = workingTime(period.end);
        return period.start >= first.start && period.start < first.end && period.end > last.start && period.end <= last.end;
    };

    var isSelectable = function (period) {
        return !isClosed(common.atHour(period.start, 0))
            && !isClosed(common.atHour(period.end, 0))
            && isWithinHours(period)
            && busyWithin(period.start, period.end).length === 0;
    };

    var background = function (state, start, end, allDay) {
        return {
            start: start,
            end: end,
            allDay: allDay,
            display: "background",
            title: titles[state],
            classNames: ["booking-slot", "booking-slot--" + state]
        };
    };

    /* FullCalendar events for the days a view shows, plus the chosen period. */
    var events = function (view, period) {
        var result = [];
        var isMonth = view.type === "dayGridMonth";

        for (var day = new Date(view.activeStart); day < view.activeEnd; day = common.addDays(day, 1)) {
            if (isClosed(day)) continue;

            if (isMonth) {
                var slot = background(dayState(day), day, common.addDays(day, 1), true);
                // The bar with the chosen period takes the place of the day's label.
                if (period && common.overlaps(period.start, period.end, day, common.addDays(day, 1))) slot.title = "";
                result.push(slot);
                continue;
            }

            var opening = workingTime(day).start;
            var closing = workingTime(day).end;
            freeWithin(day).forEach(function (item) {
                result.push(background("free", item.start, item.end, false));
            });
            busyWithin(opening, closing).forEach(function (item) {
                result.push(background("busy", new Date(Math.max(item.start, opening)), new Date(Math.min(item.end, closing)), false));
            });
        }

        if (period) {
            result.push(isMonth
                ? {
                    start: common.toDate(period.start),
                    end: common.toDate(common.addDays(period.end, 1)),
                    allDay: true,
                    title: "Twój termin",
                    classNames: ["booking-selected"]
                }
                : { start: period.start, end: period.end, title: "Twój termin", classNames: ["booking-selected"] });
        }

        return result;
    };

    var fetchBusy = function (machineId, start, end) {
        return common.request("/api/machines/" + encodeURIComponent(machineId) + "/availability?from="
            + common.toDateTime(start) + "&to=" + common.toDateTime(end));
    };

    /* Resolves with false when a newer load has started meanwhile: a slower answer
       for the previous machine or month must not win. */
    var load = async function (machineId, view) {
        var number = ++loadNumber;
        try {
            var items = await fetchBusy(machineId, view.activeStart, view.activeEnd);
            if (number !== loadNumber) return false;
            busy = items.map(function (item) {
                return { start: new Date(item.startsAt), end: new Date(item.endsAt) };
            });
            return true;
        } catch (error) {
            if (number !== loadNumber) return false;
            busy = [];
            throw error;
        }
    };

    /* Options that are the same in both calendars. */
    var calendarOptions = {
        locale: "pl",
        initialView: "dayGridMonth",
        validRange: function (now) {
            return { start: new Date(now.getFullYear(), now.getMonth(), 1), end: common.addDays(rules.lastDay, 1) };
        },
        height: "auto",
        fixedWeekCount: false,
        navLinks: true,
        dayHeaderFormat: { weekday: "short" },
        buttonHints: { prev: "Poprzedni okres", next: "Następny okres" },
        selectable: true,
        longPressDelay: 350,
        selectAllow: function (info) {
            return isSelectable(toPeriod(info.start, info.end, info.allDay));
        }
    };

    return {
        calendarOptions: calendarOptions,
        closedReason: closedReason,
        dayState: dayState,
        events: events,
        fetchBusy: fetchBusy,
        hoursOn: hoursOn,
        isSelectable: isSelectable,
        isWithinHours: isWithinHours,
        load: load,
        toPeriod: toPeriod
    };
};
