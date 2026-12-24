/* =========================================================
 * HRM Leave Pending Applications
 * Review pending leave applications and withdraw if needed.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeavePendingApplication.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeavePendingApplicationGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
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
                            toast("error", "Failed to load leave options.");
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

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leavePendingApplicationFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leavePendingApplicationFilterType"), typeItems(), "All leave types");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const employeeId = $("#leavePendingApplicationFilterEmployee").val();
            const leaveTypeId = $("#leavePendingApplicationFilterType").val();
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            return params;
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeavePendingApplicationName").text(
                (data.employeeName || "this employee") + " - " + (data.leaveTypeName || "leave"));
            $("#deleteLeavePendingApplicationError").prop("hidden", true).text("");
            App.openModal($("#deleteLeavePendingApplicationModal"));
        }

        $("#leavePendingApplicationFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leavePendingApplicationReset").on("click", function () {
            setSelectValue("#leavePendingApplicationFilterEmployee", "");
            setSelectValue("#leavePendingApplicationFilterType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#confirmDeleteLeavePendingApplication").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeavePendingApplicationError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeavePendingApplicationModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Pending leave application withdrawn.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeavePendingApplicationError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to withdraw pending applications.");
                    } else {
                        toast("error", "Unable to withdraw the leave application.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("LeavePendingApplicationGrid", {
            title: "Pending Leave Applications",
            exportFileName: "pending-leave-applications.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () {
                        toast("error", "Failed to load pending leave applications.");
                    });
            },
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.5,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const meta = [params.data.employeeNo, params.data.departmentName]
                            .filter(Boolean)
                            .map(App.escapeHtml)
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + meta + "</div>" : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.9, minWidth: 120 },
                {
                    field: "fromDate",
                    headerName: "Dates",
                    flex: 1,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const from = App.formatDate(params.data.fromDate);
                        const to = App.formatDate(params.data.toDate);
                        const half = params.data.isHalfDay
                            ? ' <span class="badge badge-warning">Half day</span>'
                            : "";
                        return App.escapeHtml(from === to ? from : from + " - " + to) + half;
                    }
                },
                {
                    field: "totalDays",
                    headerName: "Days",
                    flex: 0.55,
                    minWidth: 75,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.4,
                    minWidth: 150,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "supportingDocumentName",
                    headerName: "Document",
                    flex: 0.9,
                    minWidth: 115,
                    cellRenderer: function (params) {
                        if (!params.data || !params.data.supportingDocumentName) {
                            return '<span class="muted">-</span>';
                        }
                        if (params.data.supportingDocumentPath) {
                            return '<a href="' + App.escapeHtml(params.data.supportingDocumentPath) +
                                '" target="_blank" rel="noopener">' +
                                App.escapeHtml(params.data.supportingDocumentName) + "</a>";
                        }
                        return App.escapeHtml(params.data.supportingDocumentName);
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.7,
                    minWidth: 95,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.labelBadge(params.data.status, {
                                Pending: "warning",
                                Approved: "success",
                                Rejected: "danger",
                                Cancelled: "muted"
                            }, "muted")
                            : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: false,
                    canDelete: canDelete,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) {
                        return (data.employeeName || "employee") + " leave application";
                    }
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
