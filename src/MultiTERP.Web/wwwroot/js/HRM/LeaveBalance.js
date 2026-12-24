/* =========================================================
 * HRM Leave Balance
 * Employee-wise allocated, availed and remaining balances.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveBalanceGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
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

        function optionItems(list) {
            return (list || []).map(function (item) {
                return { id: item.id, name: item.name + (item.code ? " (" + item.code + ")" : "") };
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
            const currentYear = String(new Date().getFullYear());
            App.fillSelect($("#leaveBalanceYear"), yearItems(), "Current year");
            $("#leaveBalanceYear").val(currentYear);
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2("#leaveBalanceYear");
            }
            App.fillSelect($("#leaveBalanceEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveBalanceType"), optionItems(lookups.leaveTypes), "All leave types");
            App.fillSelect($("#leaveBalanceDepartment"), optionItems(lookups.departments), "All departments");
            App.fillSelect($("#leaveBalanceBranch"), optionItems(lookups.branches), "All branches");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveBalanceYear").val();
            const employeeId = $("#leaveBalanceEmployee").val();
            const leaveTypeId = $("#leaveBalanceType").val();
            const departmentId = $("#leaveBalanceDepartment").val();
            const branchId = $("#leaveBalanceBranch").val();
            if (year && year !== String(new Date().getFullYear())) {
                params.leaveYear = year;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            if (departmentId) {
                params.departmentId = departmentId;
            }
            if (branchId) {
                params.branchId = branchId;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load leave balances.");
                });
        }

        $("#leaveBalanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveBalanceReset").on("click", function () {
            setSelectValue("#leaveBalanceYear", String(new Date().getFullYear()));
            setSelectValue("#leaveBalanceEmployee", "");
            setSelectValue("#leaveBalanceType", "");
            setSelectValue("#leaveBalanceDepartment", "");
            setSelectValue("#leaveBalanceBranch", "");
            if (grid) {
                grid.refresh();
            }
        });

        grid = window.initGrid("LeaveBalanceGrid", {
            title: "Leave Balance",
            exportFileName: "leave-balances.csv",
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
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(function (x) { return Boolean(x); })
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 125 },
                { field: "leaveYear", headerName: "Year", flex: 0.4, minWidth: 65 },
                {
                    field: "allocatedDays",
                    headerName: "Allocated",
                    flex: 0.7,
                    minWidth: 95,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "availedDays",
                    headerName: "Availed",
                    flex: 0.7,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "adjustmentDays",
                    headerName: "Adjustment",
                    flex: 0.65,
                    minWidth: 95,
                    valueFormatter: function (params) {
                        const days = Number(params.value) || 0;
                        return (days > 0 ? "+" : "") + App.formatQty(days);
                    }
                },
                {
                    field: "remainingDays",
                    headerName: "Remaining",
                    flex: 0.75,
                    minWidth: 100,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const remaining = Number(params.data.remainingDays) || 0;
                        const tone = remaining > 0 ? "success" : (remaining < 0 ? "danger" : "muted");
                        return App.toneBadge(App.formatQty(remaining) + " day(s)", tone);
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            if (grid) {
                grid.refresh();
            }
        });
    });
})(window.jQuery);
