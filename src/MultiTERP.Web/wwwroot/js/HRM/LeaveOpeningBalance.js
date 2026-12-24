/* =========================================================
 * HRM Leave Opening Balance
 * Employee-wise opening leave balances by leave year.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveOpeningBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveOpeningBalanceGrid");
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
            App.fillSelect($("#leaveOpeningBalanceFilterYear"), yearItems(), "All years");
            App.fillSelect($("#leaveOpeningBalanceFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveOpeningBalanceFilterType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveOpeningBalanceEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveOpeningBalanceType"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveOpeningBalanceFilterYear").val();
            const employeeId = $("#leaveOpeningBalanceFilterEmployee").val();
            const leaveTypeId = $("#leaveOpeningBalanceFilterType").val();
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
                    toast("error", "Failed to load opening balances.");
                });
        }

        function resetForm() {
            document.getElementById("leaveOpeningBalanceForm").reset();
            $("#leaveOpeningBalanceId").val("");
            setSelectValue("#leaveOpeningBalanceEmployee", "");
            setSelectValue("#leaveOpeningBalanceType", "");
            $("#leaveOpeningBalanceYear").val(String(new Date().getFullYear()));
            $("#leaveOpeningBalanceDays").val("0");
            $("#leaveOpeningBalanceRemarks").val("");
            App.clearFormErrors("#leaveOpeningBalanceForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveOpeningBalanceModalTitle").text("New opening balance");
                App.openModal($("#leaveOpeningBalanceModal"));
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
                $("#leaveOpeningBalanceId").val(data.id);
                setSelectValue("#leaveOpeningBalanceEmployee", data.employeeId);
                setSelectValue("#leaveOpeningBalanceType", data.leaveTypeId);
                $("#leaveOpeningBalanceYear").val(data.leaveYear);
                $("#leaveOpeningBalanceDays").val(data.openingDays);
                $("#leaveOpeningBalanceRemarks").val(data.remarks || "");
                $("#leaveOpeningBalanceModalTitle").text("Edit opening balance");
                App.openModal($("#leaveOpeningBalanceModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " - " +
                (data.leaveTypeName || "leave") + " (" + data.leaveYear + ")";
            $("#deleteLeaveOpeningBalanceName").text(name);
            $("#deleteLeaveOpeningBalanceError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveOpeningBalanceModal"));
        }

        $("#leaveOpeningBalanceFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveOpeningBalanceReset").on("click", function () {
            setSelectValue("#leaveOpeningBalanceFilterYear", "");
            setSelectValue("#leaveOpeningBalanceFilterEmployee", "");
            setSelectValue("#leaveOpeningBalanceFilterType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveOpeningBalanceForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveOpeningBalanceForm");

            const id = $("#leaveOpeningBalanceId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#leaveOpeningBalanceEmployee").val(),
                LeaveTypeId: $("#leaveOpeningBalanceType").val(),
                LeaveYear: $("#leaveOpeningBalanceYear").val() || 0,
                OpeningDays: $("#leaveOpeningBalanceDays").val() || 0,
                Remarks: $("#leaveOpeningBalanceRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveOpeningBalanceSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveOpeningBalanceModal"));
                    toast("success", response.message || (isEdit ? "Opening balance updated." : "Opening balance saved."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveOpeningBalanceForm");
                    } else {
                        toast("error", "Unable to save the opening balance.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveOpeningBalance").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveOpeningBalanceError").prop("hidden", true).text("");
            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveOpeningBalanceModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Opening balance deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveOpeningBalanceError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to delete the opening balance.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("LeaveOpeningBalanceGrid", {
            title: "Leave Opening Balance",
            exportFileName: "leave-opening-balance.csv",
            rowData: loadData,
            buttons: canCreate ? [{
                html: icons.add + "<span>New opening balance</span>",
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
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 130 },
                { field: "leaveYear", headerName: "Leave year", flex: 0.55, minWidth: 85 },
                {
                    field: "openingDays",
                    headerName: "Opening days",
                    flex: 0.75,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.5,
                    minWidth: 160,
                    valueFormatter: function (params) { return params.value || "-"; }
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
                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }
                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit opening balance";
                            editButton.setAttribute("aria-label", editButton.title);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () { openEditModal(params.data); });
                            wrap.appendChild(editButton);
                        }
                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete opening balance";
                            deleteButton.setAttribute("aria-label", deleteButton.title);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () { openDeleteModal(params.data); });
                            wrap.appendChild(deleteButton);
                        }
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
