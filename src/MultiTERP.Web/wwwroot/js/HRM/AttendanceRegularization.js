/* =========================================================
 * HRM Attendance Regularization
 * Raise and manage employee attendance regularization requests.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceRegularization.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceRegularizationGrid");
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
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load attendance options.");
                            resolve(null);
                        });
                });
            }

            return lookupsPromise;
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

        function setDateTimeValue(selector, value) {
            $(selector).val(value ? String(value).slice(0, 16) : "");
        }

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#attendanceRegularizationEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#attendanceRegularizationFormEmployee"), employeeItems(), "Select employee");
        }

        function filterParams() {
            const params = {};
            const status = $("#attendanceRegularizationStatus").val();
            const employeeId = $("#attendanceRegularizationEmployee").val();
            if (status) {
                params.status = status;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load regularization requests.");
                });
        }

        const statusTones = {
            Pending: "warning",
            Approved: "success",
            Rejected: "danger"
        };

        const typeLabels = {
            Correction: "Correction",
            MissingPunch: "Missing punch",
            Regularization: "Regularization",
            OutOfOffice: "Out of office"
        };

        const attendanceStatusLabels = {
            Present: "Present",
            Absent: "Absent",
            Late: "Late",
            HalfDay: "Half day",
            Leave: "Leave",
            OutOfOffice: "Out of office",
            Holiday: "Holiday",
            WeeklyOff: "Weekly off",
            MissingCheckIn: "Missing check-in",
            MissingCheckOut: "Missing check-out"
        };

        function requestStatusBadge(value) {
            return App.toneBadge(value || "Pending", statusTones[value] || "muted");
        }

        function requestedStatusBadge(value) {
            return App.toneBadge(attendanceStatusLabels[value] || value || "-", "info");
        }

        function typeLabel(value) {
            return typeLabels[value] || value || "-";
        }

        function formatClock(value) {
            return value ? App.formatTime(value) : "—";
        }

        function resetForm() {
            const form = document.getElementById("attendanceRegularizationForm");
            form.reset();
            $("#attendanceRegularizationId").val("");
            setSelectValue("#attendanceRegularizationFormEmployee", "");
            setDateValue("#attendanceRegularizationDate", App.localTodayIso());
            setSelectValue("#attendanceRegularizationType", "Correction");
            setSelectValue("#attendanceRegularizationRequestedStatus", "Present");
            setDateTimeValue("#attendanceRegularizationCheckIn", "");
            setDateTimeValue("#attendanceRegularizationCheckOut", "");
            $("#attendanceRegularizationReason").val("");
            App.clearFormErrors("#attendanceRegularizationForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#attendanceRegularizationModalTitle").text("New regularization request");
                $("#attendanceRegularizationSaveText").text("Submit request");
                App.openModal($("#attendanceRegularizationModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "Only pending regularization requests can be edited.");
                return;
            }

            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#attendanceRegularizationModalTitle").text("Edit regularization request");
                $("#attendanceRegularizationSaveText").text("Save changes");
                $("#attendanceRegularizationId").val(data.id);
                setSelectValue("#attendanceRegularizationFormEmployee", data.employeeId);
                setDateValue("#attendanceRegularizationDate", App.isoDate(data.attendanceDate));
                setSelectValue("#attendanceRegularizationType", data.requestType || "Correction");
                setSelectValue("#attendanceRegularizationRequestedStatus", data.requestedStatus || "Present");
                setDateTimeValue("#attendanceRegularizationCheckIn", data.requestedCheckIn);
                setDateTimeValue("#attendanceRegularizationCheckOut", data.requestedCheckOut);
                $("#attendanceRegularizationReason").val(data.reason || "");
                App.openModal($("#attendanceRegularizationModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "Only pending regularization requests can be deleted.");
                return;
            }

            pendingDelete = data;
            const name = (data.employeeName || "this employee") +
                " on " + App.formatDate(data.attendanceDate);
            $("#deleteAttendanceRegularizationName").text(name);
            $("#deleteAttendanceRegularizationError").prop("hidden", true).text("");
            App.openModal($("#deleteAttendanceRegularizationModal"));
        }

        $("#attendanceRegularizationFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceRegularizationReset").on("click", function () {
            setSelectValue("#attendanceRegularizationStatus", "");
            setSelectValue("#attendanceRegularizationEmployee", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceRegularizationForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceRegularizationForm");

            const id = $("#attendanceRegularizationId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#attendanceRegularizationFormEmployee").val(),
                AttendanceDate: $("#attendanceRegularizationDate").val(),
                RequestType: $("#attendanceRegularizationType").val(),
                RequestedCheckIn: $("#attendanceRegularizationCheckIn").val() || null,
                RequestedCheckOut: $("#attendanceRegularizationCheckOut").val() || null,
                RequestedStatus: $("#attendanceRegularizationRequestedStatus").val(),
                Reason: $("#attendanceRegularizationReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendanceRegularizationSave").prop("disabled", true);
            $("#attendanceRegularizationSaveText").text("Saving...");
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#attendanceRegularizationModal"));
                    toast("success", response.message || (isEdit ? "Regularization request updated." : "Regularization request created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendanceRegularizationForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save regularization requests.");
                    } else {
                        toast("error", "Unable to save the regularization request.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#attendanceRegularizationSaveText").text(isEdit ? "Save changes" : "Submit request");
                });
        });

        $("#confirmDeleteAttendanceRegularization").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteAttendanceRegularizationError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteAttendanceRegularizationModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Regularization request deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteAttendanceRegularizationError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete regularization requests.");
                    } else {
                        toast("error", "Unable to delete the regularization request.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New request</span>",
                className: "cg-btn cg-btn-primary",
                title: "Raise a regularization request",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("AttendanceRegularizationGrid", {
            title: "Attendance Regularization",
            exportFileName: "attendance-regularization.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) + "</div>"
                                : "");
                    }
                },
                {
                    field: "attendanceDate",
                    headerName: "Date",
                    flex: 0.9,
                    minWidth: 115,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "requestType",
                    headerName: "Type",
                    flex: 1,
                    minWidth: 125,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.toneBadge(typeLabel(params.data.requestType), "info")
                            : "";
                    }
                },
                {
                    field: "requestedStatus",
                    headerName: "Requested status",
                    flex: 1.1,
                    minWidth: 135,
                    cellRenderer: function (params) {
                        return params.data ? requestedStatusBadge(params.data.requestedStatus) : "";
                    }
                },
                {
                    field: "requestedCheckIn",
                    headerName: "Req. check in",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "requestedCheckOut",
                    headerName: "Req. check out",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.6,
                    minWidth: 170,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = requestStatusBadge(params.data.status);
                        const remarks = params.data.approverRemarks
                            ? '<div class="muted">' + App.escapeHtml(params.data.approverRemarks) + "</div>"
                            : "";
                        return badge + remarks;
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 110,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (params.data.status !== "Pending" || (!canUpdate && !canDelete)) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = params.data.employeeName || "request";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit request for " + name;
                            editButton.setAttribute("aria-label", editButton.title);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditModal(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete request for " + name;
                            deleteButton.setAttribute("aria-label", deleteButton.title);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            fillModalSelects();
        });
    });
})(window.jQuery);
