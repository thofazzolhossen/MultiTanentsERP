/* =========================================================
 * HRM Employee Shift Assignment
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeShiftAssignment.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeShiftAssignmentGrid");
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
                        toast("error", "Failed to load assignment form options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee shift assignments.");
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
            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });

            App.fillSelect($("#assignmentEmployee"), employeeItems, "Select employee");
            App.fillSelect($("#assignmentShift"), optionItems(lookups.shifts), "Select shift");
            App.fillSelect($("#assignmentSchedule"), optionItems(lookups.shiftSchedules), "Use default shift timings");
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
            const form = document.getElementById("employeeShiftAssignmentForm");
            form.reset();
            $("#employeeShiftAssignmentId").val("");
            setDateValue("#assignmentEffectiveFrom", App.localTodayIso());
            setDateValue("#assignmentEffectiveTo", "");
            $("#assignmentIsActive").prop("checked", true);
            $(".modal-body select", $("#employeeShiftAssignmentModal")).each(function () {
                setSelectValue(this, "");
            });
            App.clearFormErrors("#employeeShiftAssignmentForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#employeeShiftAssignmentModalTitle").text("New shift assignment");
                $("#employeeShiftAssignmentSaveText").text("Create assignment");
                App.openModal($("#employeeShiftAssignmentModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#employeeShiftAssignmentModalTitle").text("Edit shift assignment");
                $("#employeeShiftAssignmentSaveText").text("Save changes");
                $("#employeeShiftAssignmentId").val(data.id);
                setSelectValue("#assignmentEmployee", data.employeeId);
                setSelectValue("#assignmentShift", data.shiftId);
                setSelectValue("#assignmentSchedule", data.shiftScheduleId);
                setDateValue("#assignmentEffectiveFrom", App.isoDate(data.effectiveFrom));
                setDateValue("#assignmentEffectiveTo", App.isoDate(data.effectiveTo));
                $("#assignmentRemarks").val(data.remarks || "");
                $("#assignmentIsActive").prop("checked", data.isActive === true);
                App.openModal($("#employeeShiftAssignmentModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteEmployeeShiftAssignmentName").text(data.employeeName || "this employee");
            $("#deleteEmployeeShiftAssignmentError").prop("hidden", true).text("");
            App.openModal($("#deleteEmployeeShiftAssignmentModal"));
        }

        $("#employeeShiftAssignmentForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#employeeShiftAssignmentForm");

            const id = $("#employeeShiftAssignmentId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#assignmentEmployee").val(),
                ShiftId: $("#assignmentShift").val(),
                ShiftScheduleId: $("#assignmentSchedule").val() || null,
                EffectiveFrom: $("#assignmentEffectiveFrom").val(),
                EffectiveTo: $("#assignmentEffectiveTo").val() || null,
                Remarks: $("#assignmentRemarks").val(),
                IsActive: $("#assignmentIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#employeeShiftAssignmentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#employeeShiftAssignmentModal"));
                    toast("success", response.message || (isEdit ? "Employee shift assignment updated." : "Employee shift assigned."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#employeeShiftAssignmentForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save shift assignments.");
                    } else {
                        toast("error", "Unable to save the shift assignment.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteEmployeeShiftAssignment").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteEmployeeShiftAssignmentError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteEmployeeShiftAssignmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee shift assignment deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteEmployeeShiftAssignmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete shift assignments.");
                    } else {
                        toast("error", "Unable to delete the shift assignment.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function dateRangeText(from, to) {
            const start = App.formatDate(App.dateOnly(from));
            return to
                ? start + " to " + App.formatDate(App.dateOnly(to))
                : start + " onwards";
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New assignment</span>",
                className: "cg-btn cg-btn-primary",
                title: "Assign an employee to a shift",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeShiftAssignmentGrid", {
            title: "Employee Shift Assignments",
            exportFileName: "employee-shift-assignments.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.8,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.employeeNo || "") + "</div>";
                    }
                },
                {
                    field: "shiftName",
                    headerName: "Shift",
                    flex: 1.3,
                    minWidth: 140,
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
                    field: "shiftScheduleTitle",
                    headerName: "Schedule",
                    flex: 1.4,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "Default timings";
                    }
                },
                {
                    field: "effectiveFrom",
                    headerName: "Effective",
                    flex: 1.4,
                    minWidth: 190,
                    valueGetter: function (params) {
                        return App.dateOnly(params.data.effectiveFrom) + "|" + (App.dateOnly(params.data.effectiveTo) || "");
                    },
                    valueFormatter: function (params) {
                        return dateRangeText(params.data.effectiveFrom, params.data.effectiveTo);
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.4,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "-";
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
