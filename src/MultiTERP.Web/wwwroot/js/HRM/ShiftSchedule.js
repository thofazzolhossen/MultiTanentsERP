/* =========================================================
 * HRM Shift Schedule
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("ShiftSchedule.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("ShiftScheduleGrid");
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
        let lookups = null;
        let lookupsPromise = null;
        let pendingDelete = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = ajax({ url: config.lookupsUrl, method: "GET" })
                    .then(function (data) {
                        lookups = data || {};
                        return lookups;
                    })
                    .fail(function () {
                        lookupsPromise = null;
                        toast("error", "Failed to load shift options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load shift schedules.");
                });
        }

        function optionItems(items) {
            return (items || []).map(function (x) {
                return {
                    id: x.id,
                    name: x.code ? x.name + " (" + x.code + ")" : x.name
                };
            });
        }

        function fillSelects() {
            App.fillSelect($("#shiftScheduleShift"), optionItems(lookups.shifts), "Select shift");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("shiftScheduleForm");
            form.reset();
            $("#shiftScheduleId").val("");
            setDateValue("#shiftScheduleEffectiveFrom", App.localTodayIso());
            setDateValue("#shiftScheduleEffectiveTo", "");
            $("#shiftScheduleWorkingHours").val("8");
            $("#shiftScheduleBreak").val("0");
            $("#shiftScheduleGrace").val("0");
            $("#shiftScheduleOvertimeAfter").val("0");
            $("#shiftScheduleIsActive").prop("checked", true);
            setSelectValue("#shiftScheduleShift", "");
            App.clearFormErrors("#shiftScheduleForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#shiftScheduleModalTitle").text("New shift schedule");
                $("#shiftScheduleSaveText").text("Create schedule");
                App.openModal($("#shiftScheduleModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#shiftScheduleModalTitle").text("Edit shift schedule");
                $("#shiftScheduleSaveText").text("Save changes");
                $("#shiftScheduleId").val(data.id);
                setSelectValue("#shiftScheduleShift", data.shiftId);
                $("#shiftScheduleTitle").val(data.title || "");
                $("#shiftScheduleWorkingHours").val(data.workingHours);
                $("#shiftScheduleBreak").val(data.breakMinutes);
                $("#shiftScheduleGrace").val(data.graceMinutes);
                $("#shiftScheduleOvertimeAfter").val(data.overtimeAfterMinutes);
                setDateValue("#shiftScheduleEffectiveFrom", App.isoDate(data.effectiveFrom));
                setDateValue("#shiftScheduleEffectiveTo", App.isoDate(data.effectiveTo));
                $("#shiftScheduleDescription").val(data.description || "");
                $("#shiftScheduleIsFlexible").prop("checked", data.isFlexible === true);
                $("#shiftScheduleIsActive").prop("checked", data.isActive === true);
                App.openModal($("#shiftScheduleModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteShiftScheduleName").text(data.title || "this schedule");
            $("#deleteShiftScheduleError").prop("hidden", true).text("");
            App.openModal($("#deleteShiftScheduleModal"));
        }

        $("#shiftScheduleForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#shiftScheduleForm");

            const id = $("#shiftScheduleId").val();
            const isEdit = Boolean(id);
            const payload = {
                ShiftId: $("#shiftScheduleShift").val(),
                Title: $("#shiftScheduleTitle").val(),
                WorkingHours: $("#shiftScheduleWorkingHours").val(),
                BreakMinutes: $("#shiftScheduleBreak").val() || 0,
                GraceMinutes: $("#shiftScheduleGrace").val() || 0,
                OvertimeAfterMinutes: $("#shiftScheduleOvertimeAfter").val() || 0,
                IsFlexible: $("#shiftScheduleIsFlexible").is(":checked"),
                EffectiveFrom: $("#shiftScheduleEffectiveFrom").val(),
                EffectiveTo: $("#shiftScheduleEffectiveTo").val() || null,
                Description: $("#shiftScheduleDescription").val(),
                IsActive: $("#shiftScheduleIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#shiftScheduleSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#shiftScheduleModal"));
                    toast("success", response.message || (isEdit ? "Shift schedule updated." : "Shift schedule created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#shiftScheduleForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save shift schedules.");
                    } else {
                        toast("error", "Unable to save the shift schedule.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteShiftSchedule").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteShiftScheduleError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteShiftScheduleModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Shift schedule deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteShiftScheduleError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete shift schedules.");
                    } else {
                        toast("error", "Unable to delete the shift schedule.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New schedule</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a shift schedule",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("ShiftScheduleGrid", {
            title: "Shift Schedules",
            exportFileName: "shift-schedules.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "shiftName",
                    headerName: "Shift",
                    flex: 1.3,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const code = params.data.shiftCode
                            ? '<div class="muted">' + App.escapeHtml(params.data.shiftCode) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.shiftName) + "</strong>" + code;
                    }
                },
                {
                    field: "title",
                    headerName: "Schedule",
                    flex: 1.8,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.title) + "</strong>" + desc;
                    }
                },
                {
                    field: "workingHours",
                    headerName: "Hours",
                    flex: 0.7,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        return App.formatQty(params.value) + " h";
                    }
                },
                {
                    field: "breakMinutes",
                    headerName: "Break",
                    flex: 0.7,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "graceMinutes",
                    headerName: "Grace",
                    flex: 0.7,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "effectiveFrom",
                    headerName: "Effective",
                    flex: 1.4,
                    minWidth: 190,
                    valueGetter: function (params) {
                        const from = App.dateOnly(params.data.effectiveFrom);
                        const to = App.dateOnly(params.data.effectiveTo);
                        return from + "|" + (to || "");
                    },
                    valueFormatter: function (params) {
                        const from = App.formatDate(App.dateOnly(params.data.effectiveFrom));
                        const to = params.data.effectiveTo
                            ? " to " + App.formatDate(App.dateOnly(params.data.effectiveTo))
                            : " onwards";
                        return from + to;
                    }
                },
                {
                    field: "isFlexible",
                    headerName: "Flexible",
                    flex: 0.7,
                    minWidth: 90,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.isFlexible ? "Yes" : "No";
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
