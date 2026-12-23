/* =========================================================
 * HRM Holiday Calendar
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("HolidayCalendar.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("HolidayCalendarGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        let grid = null;
        let pendingDelete = null;

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load holidays.");
                });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("holidayCalendarForm");
            form.reset();
            $("#holidayCalendarId").val("");
            $("#holidayCalendarType").val("Company");
            setDateValue("#holidayCalendarDate", App.localTodayIso());
            $("#holidayCalendarRecurring").prop("checked", false);
            $("#holidayCalendarIsActive").prop("checked", true);
            App.clearFormErrors("#holidayCalendarForm");
        }

        function openCreateModal() {
            resetForm();
            $("#holidayCalendarModalTitle").text("New holiday");
            $("#holidayCalendarSaveText").text("Create holiday");
            App.openModal($("#holidayCalendarModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#holidayCalendarModalTitle").text("Edit holiday");
            $("#holidayCalendarSaveText").text("Save changes");
            $("#holidayCalendarId").val(data.id);
            $("#holidayCalendarName").val(data.name || "");
            $("#holidayCalendarType").val(data.holidayType || "Company");
            setDateValue("#holidayCalendarDate", App.isoDate(data.holidayDate));
            $("#holidayCalendarDescription").val(data.description || "");
            $("#holidayCalendarRecurring").prop("checked", data.isRecurringAnnually === true);
            $("#holidayCalendarIsActive").prop("checked", data.isActive === true);
            App.openModal($("#holidayCalendarModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteHolidayCalendarName").text(data.name || "this holiday");
            $("#deleteHolidayCalendarError").prop("hidden", true).text("");
            App.openModal($("#deleteHolidayCalendarModal"));
        }

        $("#holidayCalendarForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#holidayCalendarForm");

            const id = $("#holidayCalendarId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#holidayCalendarName").val(),
                HolidayType: $("#holidayCalendarType").val(),
                HolidayDate: $("#holidayCalendarDate").val(),
                Description: $("#holidayCalendarDescription").val(),
                IsRecurringAnnually: $("#holidayCalendarRecurring").is(":checked"),
                IsActive: $("#holidayCalendarIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#holidayCalendarSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#holidayCalendarModal"));
                    toast("success", response.message || (isEdit ? "Holiday updated." : "Holiday created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#holidayCalendarForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save holidays.");
                    } else {
                        toast("error", "Unable to save the holiday.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteHolidayCalendar").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteHolidayCalendarError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteHolidayCalendarModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Holiday deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteHolidayCalendarError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete holidays.");
                    } else {
                        toast("error", "Unable to delete the holiday.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function typeTone(type) {
            const tones = { Company: "info", Festival: "warning", National: "success", Optional: "muted" };
            return tones[type] || "muted";
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New holiday</span>",
                className: "cg-btn cg-btn-primary",
                title: "Add a holiday",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("HolidayCalendarGrid", {
            title: "Holiday Calendar",
            exportFileName: "holiday-calendar.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Holiday",
                    flex: 1.8,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + desc;
                    }
                },
                {
                    field: "holidayType",
                    headerName: "Type",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(params.data.holidayType, typeTone(params.data.holidayType));
                    }
                },
                {
                    field: "holidayDate",
                    headerName: "Date",
                    flex: 1.1,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
                    }
                },
                {
                    field: "isRecurringAnnually",
                    headerName: "Recurring",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.isRecurringAnnually ? "Annually" : "No";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.data.isActive) : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });
    });
})(window.jQuery);
