/* =========================================================
 * HRM Overtime Request
 * Raise and manage employee overtime requests.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeRequest.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeRequestGrid");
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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#overtimeRequestEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#overtimeRequestFormEmployee"), employeeItems(), "Select employee");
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

        function formatDuration(value) {
            const total = Number(value) || 0;
            if (total <= 0) {
                return "-";
            }
            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
        }

        function formatClock(value) {
            return value ? App.formatTime(value) : "-";
        }

        function filterParams() {
            const params = {};
            const status = $("#overtimeRequestStatus").val();
            const employeeId = $("#overtimeRequestEmployee").val();
            const fromDate = $("#overtimeRequestFromDate").val();
            const toDate = $("#overtimeRequestToDate").val();
            if (status) {
                params.status = status;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load overtime requests.");
                });
        }

        const statusTones = {
            Pending: "warning",
            Approved: "success",
            Rejected: "danger"
        };

        const typeLabels = {
            Weekday: "Weekday",
            Weekend: "Weekend",
            Holiday: "Holiday"
        };

        function typeLabel(value) {
            return typeLabels[value] || value || "-";
        }

        function requestStatusBadge(value) {
            return App.toneBadge(value || "Pending", statusTones[value] || "muted");
        }

        function resetForm() {
            const form = document.getElementById("overtimeRequestForm");
            form.reset();
            $("#overtimeRequestId").val("");
            setSelectValue("#overtimeRequestFormEmployee", "");
            setDateValue("#overtimeRequestDate", App.localTodayIso());
            setSelectValue("#overtimeRequestType", "Weekday");
            $("#overtimeRequestMinutes").val("60");
            setDateTimeValue("#overtimeRequestStartTime", "");
            setDateTimeValue("#overtimeRequestEndTime", "");
            $("#overtimeRequestReason").val("");
            App.clearFormErrors("#overtimeRequestForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#overtimeRequestModalTitle").text("New overtime request");
                $("#overtimeRequestSaveText").text("Submit request");
                App.openModal($("#overtimeRequestModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "Only pending overtime requests can be edited.");
                return;
            }

            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#overtimeRequestModalTitle").text("Edit overtime request");
                $("#overtimeRequestSaveText").text("Save changes");
                $("#overtimeRequestId").val(data.id);
                setSelectValue("#overtimeRequestFormEmployee", data.employeeId);
                setDateValue("#overtimeRequestDate", App.isoDate(data.overtimeDate));
                setSelectValue("#overtimeRequestType", data.overtimeType || "Weekday");
                $("#overtimeRequestMinutes").val(data.requestedMinutes);
                setDateTimeValue("#overtimeRequestStartTime", data.startTime);
                setDateTimeValue("#overtimeRequestEndTime", data.endTime);
                $("#overtimeRequestReason").val(data.reason || "");
                App.openModal($("#overtimeRequestModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "Only pending overtime requests can be deleted.");
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") +
                " on " + App.formatDate(data.overtimeDate);
            $("#deleteOvertimeRequestName").text(name);
            $("#deleteOvertimeRequestError").prop("hidden", true).text("");
            App.openModal($("#deleteOvertimeRequestModal"));
        }

        $("#overtimeRequestFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeRequestReset").on("click", function () {
            setSelectValue("#overtimeRequestStatus", "");
            setSelectValue("#overtimeRequestEmployee", "");
            setDateValue("#overtimeRequestFromDate", "");
            setDateValue("#overtimeRequestToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeRequestForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#overtimeRequestForm");

            const id = $("#overtimeRequestId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#overtimeRequestFormEmployee").val(),
                OvertimeDate: $("#overtimeRequestDate").val(),
                OvertimeType: $("#overtimeRequestType").val(),
                RequestedMinutes: $("#overtimeRequestMinutes").val() || 0,
                StartTime: $("#overtimeRequestStartTime").val() || null,
                EndTime: $("#overtimeRequestEndTime").val() || null,
                Reason: $("#overtimeRequestReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#overtimeRequestSave").prop("disabled", true);
            $("#overtimeRequestSaveText").text("Saving...");
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#overtimeRequestModal"));
                    toast("success", response.message || (isEdit ? "Overtime request updated." : "Overtime request created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#overtimeRequestForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save overtime requests.");
                    } else {
                        toast("error", "Unable to save the overtime request.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#overtimeRequestSaveText").text(isEdit ? "Save changes" : "Submit request");
                });
        });

        $("#confirmDeleteOvertimeRequest").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteOvertimeRequestError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteOvertimeRequestModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Overtime request deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteOvertimeRequestError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete overtime requests.");
                    } else {
                        toast("error", "Unable to delete the overtime request.");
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
                title: "Raise an overtime request",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("OvertimeRequestGrid", {
            title: "Overtime Request",
            exportFileName: "overtime-requests.csv",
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
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) +
                                  (params.data.departmentName ? " - " + App.escapeHtml(params.data.departmentName) : "") +
                                  "</div>"
                                : "");
                    }
                },
                {
                    field: "overtimeDate",
                    headerName: "Date",
                    flex: 0.9,
                    minWidth: 115,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "overtimeType",
                    headerName: "Type",
                    flex: 0.8,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.toneBadge(typeLabel(params.data.overtimeType), "info")
                            : "";
                    }
                },
                {
                    field: "requestedMinutes",
                    headerName: "Requested",
                    flex: 0.85,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "startTime",
                    headerName: "Start",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "endTime",
                    headerName: "End",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatClock(params.value);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.5,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 115,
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
                    minWidth: 105,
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
                            editButton.title = "Edit overtime request for " + name;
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
                            deleteButton.title = "Delete overtime request for " + name;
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
