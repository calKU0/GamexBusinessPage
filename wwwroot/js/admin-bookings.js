/* Bookings panel: list, calendar and editor over /api/admin/bookings. */
(function () {
    "use strict";

    var root = document.getElementById("admin-bookings");
    if (!root) return;

    var api = "/api/admin/bookings";
    var common = window.GamexBooking;
    var byId = function (id) { return document.getElementById(id); };

    var statusNames = { Pending: "Do potwierdzenia", Confirmed: "Potwierdzona", Cancelled: "Anulowana" };
    var dateFormat = new Intl.DateTimeFormat("pl-PL", { weekday: "short", day: "numeric", month: "short", year: "numeric" });
    var timeFormat = new Intl.DateTimeFormat("pl-PL", { hour: "numeric", minute: "2-digit" });

    var filters = byId("booking-filters");
    var editor = byId("booking-editor");
    var modal = null;
    var calendar = null;
    var editing = null;
    var sort = { by: "start", descending: false };
    var page = 1;
    var requestNumber = 0;

    var send = function (method, url, body) {
        var headers = { "Content-Type": "application/json", "RequestVerificationToken": root.dataset.token };
        // Some IIS servers refuse PUT and DELETE themselves, so those travel as POST.
        if (method === "PUT" || method === "DELETE") headers["X-HTTP-Method-Override"] = method;

        return common.request(url, {
            method: method === "GET" ? "GET" : "POST",
            headers: headers,
            body: body ? JSON.stringify(body) : undefined
        });
    };

    var showMessage = function (text, isError) {
        var message = byId("bookings-message");
        message.textContent = text;
        message.className = "alert " + (isError ? "alert-danger" : "alert-success");
        message.hidden = !text;
    };

    /* ---------------------------------------------------------------- list */

    var element = function (tag, className, text) {
        var result = document.createElement(tag);
        if (className) result.className = className;
        // textContent, never innerHTML: names and notes are typed by strangers.
        if (text !== undefined) result.textContent = text;
        return result;
    };

    var cell = function (main, detail) {
        var result = element("td", "", main);
        if (detail) result.append(element("small", "", detail));
        return result;
    };

    var button = function (text, className, action) {
        var result = element("button", "btn btn-sm " + className, text);
        result.type = "button";
        result.addEventListener("click", action);
        return result;
    };

    var formatPeriod = function (booking) {
        var start = new Date(booking.startsAt);
        var end = new Date(booking.endsAt);
        return common.toDate(start) === common.toDate(end)
            ? [dateFormat.format(start), timeFormat.format(start) + " – " + timeFormat.format(end)]
            : [dateFormat.format(start) + ", " + timeFormat.format(start), "do " + dateFormat.format(end) + ", " + timeFormat.format(end)];
    };

    var row = function (booking) {
        var period = formatPeriod(booking);
        var result = element("tr");
        var status = element("td");
        status.append(element("span", "booking-status booking-status--" + booking.status.toLowerCase(), statusNames[booking.status]));

        var actions = element("td", "text-end");
        var group = element("div", "d-inline-flex gap-2");
        if (booking.status === "Pending") {
            group.append(button("Potwierdź", "btn-outline-light", function () { changeStatus(booking, "confirm"); }));
        }
        group.append(button("Edytuj", "btn-outline-light", function () { openEditor(booking); }));
        if (booking.status !== "Cancelled") {
            group.append(button("Anuluj", "btn-outline-danger", function () { changeStatus(booking, "cancel"); }));
        }
        actions.append(group);

        result.append(
            cell(booking.reference),
            cell(period[0], period[1]),
            cell(booking.machineName, booking.siteAddress),
            cell(booking.firstName + " " + booking.lastName, booking.phone),
            status,
            actions);
        return result;
    };

    var filterParameters = function () {
        var parameters = new URLSearchParams();
        new FormData(filters).forEach(function (value, name) {
            if (value) parameters.set(name, value);
        });
        return parameters;
    };

    var loadList = async function () {
        var number = ++requestNumber;
        var parameters = filterParameters();
        parameters.set("sort", sort.by);
        parameters.set("desc", sort.descending);
        parameters.set("page", page);
        if (parameters.has("to")) {
            // The day typed in "to" is meant to be included.
            parameters.set("to", common.toDate(common.addDays(new Date(parameters.get("to") + "T00:00:00"), 1)));
        }

        try {
            var result = await send("GET", api + "?" + parameters);
            if (number !== requestNumber) return;

            page = result.page;
            var pages = Math.max(1, Math.ceil(result.total / result.pageSize));
            var rows = result.items.map(row);
            if (rows.length === 0) {
                var empty = element("td", "text-center text-secondary py-4", "Brak rezerwacji dla wybranych filtrów.");
                empty.colSpan = 6;
                rows = [element("tr")];
                rows[0].append(empty);
            }

            byId("bookings-rows").replaceChildren.apply(byId("bookings-rows"), rows);
            byId("bookings-count").textContent = "Rezerwacje: " + result.total + ", strona " + page + " z " + pages;
            byId("page-previous").disabled = page <= 1;
            byId("page-next").disabled = page >= pages;
        } catch (error) {
            if (number === requestNumber) showMessage(error.message, true);
        }
    };

    var loadStatistics = async function () {
        try {
            var statistics = await send("GET", api + "/statistics");
            byId("stat-pending").textContent = statistics.pending;
            byId("stat-upcoming").textContent = statistics.upcomingWeek;
            byId("stat-month").textContent = statistics.thisMonth;
            byId("stat-cancelled").textContent = statistics.cancelledThisMonth;
            byId("stat-machines").textContent = statistics.topMachines.map(function (item) {
                return item.machineName + " (" + item.bookings + ")";
            }).join(", ") || "brak rezerwacji";
        } catch (error) {
            // The list below reports the same failure.
        }
    };

    var failedMail = function (mail) {
        var result = element("li", "d-flex flex-wrap justify-content-between align-items-center gap-2 mt-2");
        var next = mail.nextAttemptAt ? new Date(mail.nextAttemptAt) : null;
        var text = element("span", "", mail.toAddress + ": " + mail.subject);
        text.append(element("small", "d-block", (next
            ? "Następna próba: " + dateFormat.format(next) + ", " + timeFormat.format(next)
            : "Strona nie będzie już próbować sama") + ". " + (mail.lastError || "")));
        result.append(text, button("Wyślij ponownie", "btn-outline-light", async function () {
            try {
                await send("POST", api + "/failed-mails/" + mail.id + "/retry");
                showMessage("Mail do " + mail.toAddress + " zostanie wysłany w ciągu kilkunastu sekund.");
            } catch (error) {
                showMessage(error.message, true);
            }
            loadFailedMails();
        }));
        return result;
    };

    var loadFailedMails = async function () {
        try {
            var mails = await send("GET", api + "/failed-mails");
            byId("failed-mails-list").replaceChildren.apply(byId("failed-mails-list"), mails.map(failedMail));
            byId("failed-mails").hidden = mails.length === 0;
        } catch (error) {
            // The list below reports the same failure.
        }
    };

    var refresh = function () {
        loadList();
        loadStatistics();
        loadFailedMails();
        if (calendar) calendar.refetchEvents();
    };

    var markSorted = function () {
        root.querySelectorAll("[data-sort]").forEach(function (header) {
            if (header.dataset.sort === sort.by) {
                header.setAttribute("aria-sort", sort.descending ? "descending" : "ascending");
            } else {
                header.removeAttribute("aria-sort");
            }
        });
    };

    root.querySelectorAll("[data-sort]").forEach(function (header) {
        header.querySelector("button").addEventListener("click", function () {
            sort = { by: header.dataset.sort, descending: sort.by === header.dataset.sort && !sort.descending };
            page = 1;
            markSorted();
            loadList();
        });
    });

    byId("page-previous").addEventListener("click", function () { page -= 1; loadList(); });
    byId("page-next").addEventListener("click", function () { page += 1; loadList(); });

    var filterTimer = 0;
    var applyFilters = function () {
        page = 1;
        loadList();
        if (calendar) calendar.refetchEvents();
    };
    filters.addEventListener("input", function (event) {
        clearTimeout(filterTimer);
        filterTimer = setTimeout(applyFilters, event.target.type === "search" ? 300 : 0);
    });
    filters.addEventListener("submit", function (event) { event.preventDefault(); applyFilters(); });

    var changeStatus = async function (booking, action) {
        var isCancel = action === "cancel";
        if (isCancel && !confirm("Anulować rezerwację " + booking.reference + "? Klient dostanie maila.")) return;

        try {
            await send(isCancel ? "DELETE" : "POST", api + "/" + booking.id + (isCancel ? "" : "/confirm"));
            showMessage("Rezerwacja " + booking.reference + (isCancel ? " została anulowana." : " została potwierdzona. Mail do klienta jest w drodze."));
        } catch (error) {
            showMessage(error.message, true);
        }
        refresh();
    };

    /* ------------------------------------------------------------ calendar */

    var createCalendar = function () {
        var container = byId("bookings-calendar");
        var workingHours = JSON.parse(container.dataset.hours);
        // The office may book any day, so a closed one gets the widest hours.
        var hoursOn = function (day) {
            return workingHours[day.getDay()] || [Number(container.dataset.openingHour), Number(container.dataset.closingHour)];
        };

        calendar = new FullCalendar.Calendar(container, {
            locale: "pl",
            initialView: "dayGridMonth",
            headerToolbar: { left: "prev,next today", center: "title", right: "dayGridMonth,timeGridWeek,timeGridDay,listMonth" },
            buttonText: { list: "Lista" },
            height: "auto",
            navLinks: true,
            nowIndicator: true,
            allDaySlot: false,
            dayMaxEvents: 4,
            slotMinTime: { hours: Number(container.dataset.openingHour) },
            slotMaxTime: { hours: Number(container.dataset.closingHour) },
            slotDuration: "01:00:00",
            displayEventEnd: true,
            eventDisplay: "block",
            selectable: true,
            select: function (info) {
                var lastDay = common.addDays(info.end, -1);
                openEditor(null, {
                    start: info.allDay ? common.atHour(info.start, hoursOn(info.start)[0]) : info.start,
                    end: info.allDay ? common.atHour(lastDay, hoursOn(lastDay)[1]) : info.end
                });
            },
            eventClick: function (info) { openEditor(info.event.extendedProps.booking); },
            events: async function (info) {
                var parameters = filterParameters();
                parameters.set("from", common.toDateTime(info.start));
                parameters.set("to", common.toDateTime(info.end));
                parameters.set("pageSize", 500);
                var result = await send("GET", api + "?" + parameters);

                return result.items.map(function (booking) {
                    return {
                        id: booking.id,
                        start: booking.startsAt,
                        end: booking.endsAt,
                        title: booking.machineName + " · " + booking.lastName,
                        classNames: ["booking-event", "booking-event--" + booking.status.toLowerCase()],
                        extendedProps: { booking: booking }
                    };
                });
            },
            eventSourceFailure: function (error) { showMessage(error.message, true); }
        });
        calendar.render();
    };

    root.querySelectorAll("[data-view]").forEach(function (toggle) {
        toggle.addEventListener("click", function () {
            var showCalendar = toggle.dataset.view === "calendar";
            root.querySelectorAll("[data-view]").forEach(function (other) {
                other.classList.toggle("active", other === toggle);
                other.setAttribute("aria-pressed", String(other === toggle));
            });
            byId("bookings-list").hidden = showCalendar;
            byId("bookings-calendar-area").hidden = !showCalendar;
            root.querySelectorAll("[data-list-only]").forEach(function (item) { item.hidden = showCalendar; });
            // Created on first use: it cannot measure itself while hidden.
            if (showCalendar && !calendar) createCalendar();
        });
    });

    /* -------------------------------------------------------------- editor */

    var fields = ["status", "firstName", "lastName", "email", "phone", "siteAddress", "customerNote", "adminNote"];

    var openEditor = function (booking, period) {
        editing = booking || null;
        editor.reset();
        common.showErrors(editor, {});
        byId("editor-problem").hidden = true;
        editor.querySelectorAll("[data-archived]").forEach(function (option) { option.remove(); });
        byId("booking-modal-title").textContent = booking ? "Rezerwacja " + booking.reference : "Nowa rezerwacja";

        var machine = editor.elements.machineId;
        if (booking) {
            // A machine withdrawn from the offer is no longer on the list.
            if (!machine.querySelector('option[value="' + booking.machineId + '"]')) {
                var option = new Option(booking.machineName + " (wycofana)", booking.machineId);
                option.dataset.archived = "";
                machine.add(option);
            }
            machine.value = booking.machineId;
            editor.elements.startsAt.value = booking.startsAt.slice(0, 16);
            editor.elements.endsAt.value = booking.endsAt.slice(0, 16);
            fields.forEach(function (name) { editor.elements[name].value = booking[name] || ""; });
        } else {
            machine.value = byId("filter-machine").value;
            editor.elements.status.value = "Confirmed";
            if (period) {
                editor.elements.startsAt.value = common.toDateTime(period.start).slice(0, 16);
                editor.elements.endsAt.value = common.toDateTime(period.end).slice(0, 16);
            }
        }

        modal = modal || new bootstrap.Modal(byId("booking-modal"));
        modal.show();
    };

    byId("booking-new").addEventListener("click", function () { openEditor(null); });

    editor.addEventListener("submit", async function (event) {
        event.preventDefault();
        var body = Object.fromEntries(new FormData(editor));
        body.machineId = body.machineId ? Number(body.machineId) : null;
        body.startsAt = body.startsAt || null;
        body.endsAt = body.endsAt || null;
        if (editing) body.version = editing.version;

        var submit = editor.querySelector('[type="submit"]');
        submit.disabled = true;
        try {
            var saved = await send(editing ? "PUT" : "POST", editing ? api + "/" + editing.id : api, body);
            modal.hide();
            showMessage("Zapisano rezerwację " + saved.reference + ".");
            refresh();
        } catch (error) {
            var allPlaced = common.showErrors(editor, error.errors || {});
            var isListed = allPlaced && Object.keys(error.errors || {}).length > 0;
            byId("editor-problem").textContent = error.message;
            byId("editor-problem").hidden = isListed;
        } finally {
            submit.disabled = false;
        }
    });

    markSorted();
    refresh();
})();
