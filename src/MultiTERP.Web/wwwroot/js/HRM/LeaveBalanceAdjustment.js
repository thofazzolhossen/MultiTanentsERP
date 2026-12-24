/* =========================================================
 * HRM Leave Balance Adjustment (Add / Deduct Leave Balance)
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveBalanceAdjustment.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveBalanceAdjustmentGrid");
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
        const formSelector = "#leaveBalanceAdjustmentForm";

        let grid = null;
        let pendingDelete = null;
        let lookups = null;
        let lookupsPromise = null;

        function todayIso() {
            return new Date().toISOString().slice(0, 10);
        }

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
            App.fillSelect($("#leaveBalanceAdjustmentFilterYear"), yearItems(), "All years");
            App.fillSelect($("#leaveBalanceAdjustmentFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveBalanceAdjustmentFilterType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveBalanceAdjustmentEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveBalanceAdjustmentLeaveType"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            $(selector).val(value || "").trigger("input").trigger("change");
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveBalanceAdjustmentFilterYear").val();
            const employeeId = $("#leaveBalanceAdjustmentFilterEmployee").val();
            const leaveTypeId = $("#leaveBalanceAdjustmentFilterType").val();
            const adjustmentType = $("#leaveBalanceAdjustmentFilterTypeOption").val();
            if (year) {
                params.leaveYear = year;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            if (adjustmentType) {
                params.adjustmentType = adjustmentType;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load leave balance adjustments.");
                });
        }

        function resetForm() {
            document.getElementById("leaveBalanceAdjustmentForm").reset();
            $("#leaveBalanceAdjustmentId").val("");
            setSelectValue("#leaveBalanceAdjustmentEmployee", "");
            setSelectValue("#leaveBalanceAdjustmentLeaveType", "");
            $("#leaveBalanceAdjustmentYear").val(String(new Date().getFullYear()));
            $("#leaveBalanceAdjustmentType").val("Add");
            $("#leaveBalanceAdjustmentDays").val("");
            setDateValue("#leaveBalanceAdjustmentDate", todayIso());
            $("#leaveBalanceAdjustmentReason").val("");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveBalanceAdjustmentModalTitle").text("New leave balance adjustment");
                $("#leaveBalanceAdjustmentSave").text("Apply adjustment");
                App.openModal($("#leaveBalanceAdjustmentModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveBalanceAdjustmentModalTitle").text("Edit leave balance adjustment");
                $("#leaveBalanceAdjustmentSave").text("Save changes");
                $("#leaveBalanceAdjustmentId").val(data.id);
                setSelectValue("#leaveBalanceAdjustmentEmployee", data.employeeId);
                setSelectValue("#leaveBalanceAdjustmentLeaveType", data.leaveTypeId);
                $("#leaveBalanceAdjustmentYear").val(data.leaveYear);
                $("#leaveBalanceAdjustmentType").val(data.adjustmentType || "Add");
                $("#leaveBalanceAdjustmentDays").val(data.days);
                setDateValue("#leaveBalanceAdjustmentDate", App.isoDate(data.adjustmentDate));
                $("#leaveBalanceAdjustmentReason").val(data.reason || "");
                App.openModal($("#leaveBalanceAdjustmentModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " - " +
                (data.leaveTypeName || "leave") + " (" + data.leaveYear + ")";
            $("#deleteLeaveBalanceAdjustmentName").text(name);
            $("#deleteLeaveBalanceAdjustmentError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveBalanceAdjustmentModal"));
        }

        $("#leaveBalanceAdjustmentFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveBalanceAdjustmentReset").on("click", function () {
            setSelectValue("#leaveBalanceAdjustmentFilterYear", "");
            setSelectValue("#leaveBalanceAdjustmentFilterEmployee", "");
            setSelectValue("#leaveBalanceAdjustmentFilterType", "");
            $("#leaveBalanceAdjustmentFilterTypeOption").val("");
            if (grid) {
                grid.refresh();
            }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveBalanceAdjustmentId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#leaveBalanceAdjustmentEmployee").val(),
                LeaveTypeId: $("#leaveBalanceAdjustmentLeaveType").val(),
                LeaveYear: $("#leaveBalanceAdjustmentYear").val() || 0,
                AdjustmentType: $("#leaveBalanceAdjustmentType").val(),
                Days: $("#leaveBalanceAdjustmentDays").val() || 0,
                AdjustmentDate: $("#leaveBalanceAdjustmentDate").val(),
                Reason: $("#leaveBalanceAdjustmentReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveBalanceAdjustmentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveBalanceAdjustmentModal"));
                    toast("success", response.message || (isEdit ? "Leave balance adjustment updated." : "Leave balance adjusted."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave balance adjustments.");
                    } else {
                        toast("error", "Unable to save the leave balance adjustment.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveBalanceAdjustment").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveBalanceAdjustmentError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveBalanceAdjustmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave balance adjustment deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveBalanceAdjustmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave balance adjustments.");
                    } else {
                        toast("error", "Unable to delete the leave balance adjustment.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New adjustment</span>",
                className: "cg-btn cg-btn-primary",
                title: "Add or deduct leave balance",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveBalanceAdjustmentGrid", {
            title: "Add / Deduct Leave Balance",
            exportFileName: "leave-balance-adjustments.csv",
            rowData: loadData,
            buttons: buttons,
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
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 130 },
                { field: "leaveYear", headerName: "Year", flex: 0.45, minWidth: 70 },
                {
                    field: "adjustmentType",
                    headerName: "Type",
                    flex: 0.6,
                    minWidth: 85,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.adjustmentType === "Deduct"
                            ? App.toneBadge("Deduct", "danger")
                            : App.toneBadge("Add", "success");
                    }
                },
                {
                    field: "days",
                    headerName: "Days",
                    flex: 0.6,
                    minWidth: 85,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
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
                    field: "adjustmentDate",
                    headerName: "Date",
                    flex: 0.75,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.employeeName || "adjustment"; }
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
