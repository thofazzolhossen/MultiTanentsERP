/* =========================================================
 * HRM Overtime Approval
 * Review pending overtime requests and approve or reject them.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeApproval.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeApprovalGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let pendingDecision = null;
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

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            const items = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#overtimeApprovalEmployee"), items, "All employees");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const status = $("#overtimeApprovalStatus").val();
            const employeeId = $("#overtimeApprovalEmployee").val();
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

        function summaryHtml(data) {
            const employee = "<strong>" + App.escapeHtml(data.employeeName || "employee") + "</strong>" +
                (data.employeeNo ? " (" + App.escapeHtml(data.employeeNo) + ")" : "");
            const date = "<strong>" + App.escapeHtml(App.formatDate(data.overtimeDate)) + "</strong>";
            const type = App.escapeHtml(typeLabel(data.overtimeType));
            const minutes = App.escapeHtml(formatDuration(data.requestedMinutes));
            const start = App.escapeHtml(formatClock(data.startTime));
            const end = App.escapeHtml(formatClock(data.endTime));
            return "Request from " + employee + " for " + date +
                "<br />Overtime type: " + type + " - Requested minutes: " + minutes +
                "<br />Start: " + start + " - End: " + end +
                "<br />Reason: " + App.escapeHtml(data.reason || "-");
        }

        function openDecisionModal(data, mode) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "This overtime request has already been processed.");
                return;
            }

            pendingDecision = { row: data, mode: mode };
            const isApprove = mode === "approve";
            App.clearFormErrors("#overtimeApprovalForm");
            $("#overtimeApprovalModalTitle").text(isApprove ? "Approve overtime request" : "Reject overtime request");
            $("#overtimeApprovalConfirmText").text(isApprove ? "Approve" : "Reject");
            $("#overtimeApprovalSummary").html(summaryHtml(data));
            $("#overtimeApprovalRemarks").val("");
            App.openModal($("#overtimeApprovalModal"));
        }

        $("#overtimeApprovalFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeApprovalReset").on("click", function () {
            setSelectValue("#overtimeApprovalStatus", "");
            setSelectValue("#overtimeApprovalEmployee", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeApprovalForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#overtimeApprovalForm");

            if (!pendingDecision) {
                return;
            }

            const decision = pendingDecision;
            const baseUrl = decision.mode === "approve" ? config.approveUrl : config.rejectUrl;
            const $button = $("#overtimeApprovalConfirm").prop("disabled", true);

            ajax({
                url: baseUrl + "?id=" + encodeURIComponent(decision.row.id),
                method: "POST",
                data: {
                    Remarks: $("#overtimeApprovalRemarks").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#overtimeApprovalModal"));
                    pendingDecision = null;
                    toast("success", response.message || (decision.mode === "approve" ? "Overtime request approved." : "Overtime request rejected."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#overtimeApprovalForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to review overtime requests.");
                    } else {
                        toast("error", "Unable to process the overtime request.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("OvertimeApprovalGrid", {
            title: "Overtime Approval",
            exportFileName: "overtime-approval.csv",
            rowData: loadData,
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
                    headerName: "Minutes",
                    flex: 0.8,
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
                    flex: 0.8,
                    minWidth: 105,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canUpdate || params.data.status !== "Pending") {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = params.data.employeeName || "request";

                        const approveButton = document.createElement("button");
                        approveButton.type = "button";
                        approveButton.className = "icon-btn icon-btn-view";
                        approveButton.title = "Approve overtime request for " + name;
                        approveButton.setAttribute("aria-label", approveButton.title);
                        approveButton.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i>';
                        approveButton.addEventListener("click", function () {
                            openDecisionModal(params.data, "approve");
                        });
                        wrap.appendChild(approveButton);

                        const rejectButton = document.createElement("button");
                        rejectButton.type = "button";
                        rejectButton.className = "icon-btn icon-btn-delete";
                        rejectButton.title = "Reject overtime request for " + name;
                        rejectButton.setAttribute("aria-label", rejectButton.title);
                        rejectButton.innerHTML = '<i class="fa-solid fa-xmark" aria-hidden="true"></i>';
                        rejectButton.addEventListener("click", function () {
                            openDecisionModal(params.data, "reject");
                        });
                        wrap.appendChild(rejectButton);

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
