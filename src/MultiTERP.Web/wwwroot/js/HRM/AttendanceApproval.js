/* =========================================================
 * HRM Attendance Approval
 * Review pending attendance regularization requests and approve/reject them.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceApproval.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceApprovalGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let pendingDecision = null;

        function filterParams() {
            const status = $("#attendanceApprovalStatus").val();
            return status ? { status: status } : {};
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load attendance requests.");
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

        function summaryHtml(data) {
            const employee = "<strong>" + App.escapeHtml(data.employeeName || "employee") + "</strong>" +
                (data.employeeNo ? " (" + App.escapeHtml(data.employeeNo) + ")" : "");
            const date = "<strong>" + App.escapeHtml(App.formatDate(data.attendanceDate)) + "</strong>";
            const type = App.escapeHtml(typeLabel(data.requestType));
            const status = App.escapeHtml(attendanceStatusLabels[data.requestedStatus] || data.requestedStatus || "-");
            const checkIn = App.escapeHtml(formatClock(data.requestedCheckIn));
            const checkOut = App.escapeHtml(formatClock(data.requestedCheckOut));
            return "Request from " + employee + " for " + date +
                "<br />Request type: " + type + " · Requested status: " + status +
                "<br />Requested check in: " + checkIn + " · Requested check out: " + checkOut +
                "<br />Reason: " + App.escapeHtml(data.reason || "—");
        }

        function openDecisionModal(data, mode) {
            if (!data) {
                return;
            }
            if (data.status !== "Pending") {
                toast("warning", "This regularization request has already been processed.");
                return;
            }

            pendingDecision = { row: data, mode: mode };
            const isApprove = mode === "approve";
            App.clearFormErrors("#attendanceApprovalForm");
            $("#attendanceApprovalModalTitle").text(isApprove ? "Approve request" : "Reject request");
            $("#attendanceApprovalConfirmText").text(isApprove ? "Approve" : "Reject");
            $("#attendanceApprovalSummary").html(summaryHtml(data));
            $("#attendanceApprovalRemarks").val("");
            App.openModal($("#attendanceApprovalModal"));
        }

        $("#attendanceApprovalFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#attendanceApprovalForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendanceApprovalForm");

            if (!pendingDecision) {
                return;
            }

            const decision = pendingDecision;
            const baseUrl = decision.mode === "approve" ? config.approveUrl : config.rejectUrl;
            const $button = $("#attendanceApprovalConfirm").prop("disabled", true);

            ajax({
                url: baseUrl + "?id=" + encodeURIComponent(decision.row.id),
                method: "POST",
                data: {
                    Remarks: $("#attendanceApprovalRemarks").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    App.closeModal($("#attendanceApprovalModal"));
                    pendingDecision = null;
                    toast("success", response.message || (decision.mode === "approve" ? "Regularization request approved." : "Regularization request rejected."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendanceApprovalForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to review attendance requests.");
                    } else {
                        toast("error", "Unable to process the attendance request.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("AttendanceApprovalGrid", {
            title: "Attendance Approval",
            exportFileName: "attendance-approval.csv",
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
                    minWidth: 120,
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
                        approveButton.title = "Approve request for " + name;
                        approveButton.setAttribute("aria-label", approveButton.title);
                        approveButton.innerHTML = '<i class="fa-solid fa-check" aria-hidden="true"></i>';
                        approveButton.addEventListener("click", function () {
                            openDecisionModal(params.data, "approve");
                        });
                        wrap.appendChild(approveButton);

                        const rejectButton = document.createElement("button");
                        rejectButton.type = "button";
                        rejectButton.className = "icon-btn icon-btn-delete";
                        rejectButton.title = "Reject request for " + name;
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
    });
})(window.jQuery);
