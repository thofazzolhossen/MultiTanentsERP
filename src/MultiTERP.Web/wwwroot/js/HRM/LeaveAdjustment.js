/* =========================================================
 * HRM Leave Adjustment
 * Add or deduct leave balance with a manual correction reason.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveAdjustment.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveAdjustmentGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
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

        function yearItems() {
            return ((lookups && lookups.years) || []).map(function (y) {
                return { id: String(y), name: String(y) };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveAdjustmentFilterYear"), yearItems(), "All years");
            App.fillSelect($("#leaveAdjustmentEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveAdjustmentType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveAdjustmentEmployeeForm"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveAdjustmentTypeForm"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveAdjustmentFilterYear").val();
            const employeeId = $("#leaveAdjustmentEmployee").val();
            const leaveTypeId = $("#leaveAdjustmentType").val();
            if (year) {
                params.leaveYear = year;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load leave adjustments.");
                });
        }

        function resetForm() {
            document.getElementById("leaveAdjustmentForm").reset();
            setSelectValue("#leaveAdjustmentEmployeeForm", "");
            setSelectValue("#leaveAdjustmentTypeForm", "");
            $("#leaveAdjustmentYear").val(String(new Date().getFullYear()));
            $("#leaveAdjustmentDays").val("");
            $("#leaveAdjustmentReason").val("");
            App.clearFormErrors("#leaveAdjustmentForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                App.openModal($("#leaveAdjustmentModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " - " +
                (data.leaveTypeName || "leave") + " (" + data.leaveYear + ")";
            $("#deleteLeaveAdjustmentName").text(name);
            $("#deleteLeaveAdjustmentError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveAdjustmentModal"));
        }

        $("#leaveAdjustmentFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveAdjustmentReset").on("click", function () {
            setSelectValue("#leaveAdjustmentFilterYear", "");
            setSelectValue("#leaveAdjustmentEmployee", "");
            setSelectValue("#leaveAdjustmentType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveAdjustmentForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveAdjustmentForm");

            const payload = {
                EmployeeId: $("#leaveAdjustmentEmployeeForm").val(),
                LeaveTypeId: $("#leaveAdjustmentTypeForm").val(),
                LeaveYear: $("#leaveAdjustmentYear").val() || 0,
                AdjustmentDays: $("#leaveAdjustmentDays").val() || 0,
                Reason: $("#leaveAdjustmentReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveAdjustmentSave").prop("disabled", true);
            ajax({
                url: config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveAdjustmentModal"));
                    toast("success", response.message || "Leave balance adjusted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveAdjustmentForm");
                    } else {
                        toast("error", "Unable to adjust the leave balance.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveAdjustment").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveAdjustmentError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveAdjustmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave adjustment reversed.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveAdjustmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to reverse the leave adjustment.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("LeaveAdjustmentGrid", {
            title: "Leave Adjustment",
            exportFileName: "leave-adjustments.csv",
            rowData: loadData,
            buttons: canCreate ? [{
                html: icons.add + "<span>New adjustment</span>",
                className: "cg-btn cg-btn-primary",
                onClick: function () { openCreateModal(); }
            }] : [],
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
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) +
                                  (params.data.departmentName ? " - " + App.escapeHtml(params.data.departmentName) : "") +
                                  "</div>"
                                : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.9, minWidth: 120 },
                { field: "leaveYear", headerName: "Year", flex: 0.45, minWidth: 70 },
                {
                    field: "adjustmentDays",
                    headerName: "Adjustment",
                    flex: 0.7,
                    minWidth: 100,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const days = Number(params.data.adjustmentDays) || 0;
                        const label = (days > 0 ? "+" : "") + App.formatQty(days) + " day(s)";
                        return App.toneBadge(label, days >= 0 ? "success" : "danger");
                    }
                },
                {
                    field: "previousBalance",
                    headerName: "Previous",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "newBalance",
                    headerName: "New balance",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.5,
                    minWidth: 160,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 0.9,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return params.value ? App.formatDate(params.value) + " " + App.formatTime(params.value) : "-";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.55,
                    minWidth: 75,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data || !canDelete) {
                            return '<span class="muted">-</span>';
                        }
                        const deleteButton = document.createElement("button");
                        deleteButton.type = "button";
                        deleteButton.className = "icon-btn icon-btn-delete";
                        deleteButton.title = "Reverse adjustment";
                        deleteButton.setAttribute("aria-label", deleteButton.title);
                        deleteButton.innerHTML = icons.trash;
                        deleteButton.addEventListener("click", function () { openDeleteModal(params.data); });
                        return deleteButton;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
