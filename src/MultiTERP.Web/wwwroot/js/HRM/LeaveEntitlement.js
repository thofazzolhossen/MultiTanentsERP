/* =========================================================
 * HRM Leave Entitlement
 * Employee-wise annual entitlement CRUD by leave type/year.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveEntitlement.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveEntitlementGrid");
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
        const formSelector = "#leaveEntitlementForm";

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
            App.fillSelect($("#leaveEntitlementFilterYear"), yearItems(), "All years");
            App.fillSelect($("#leaveEntitlementFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveEntitlementFilterType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveEntitlementEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveEntitlementType"), typeItems(), "Select leave type");
            App.fillSelect($("#leaveEntitlementYear"), yearItems(), "Select year");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function currentYearValue() {
            const years = ((lookups && lookups.years) || []).map(String);
            const current = String(new Date().getFullYear());
            return years.indexOf(current) >= 0 ? current : (years[0] || current);
        }

        function filterParams() {
            const params = {};
            const year = $("#leaveEntitlementFilterYear").val();
            const employeeId = $("#leaveEntitlementFilterEmployee").val();
            const leaveTypeId = $("#leaveEntitlementFilterType").val();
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

        function resetForm() {
            document.getElementById("leaveEntitlementForm").reset();
            $("#leaveEntitlementId").val("");
            setSelectValue("#leaveEntitlementEmployee", "");
            setSelectValue("#leaveEntitlementType", "");
            setSelectValue("#leaveEntitlementYear", currentYearValue());
            $("#leaveEntitlementDays").val("12");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                fillModalSelects();
                resetForm();
                $("#leaveEntitlementModalTitle").text("New leave entitlement");
                $("#leaveEntitlementSave").text("Create entitlement");
                App.openModal($("#leaveEntitlementModal"));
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
                fillModalSelects();
                resetForm();
                $("#leaveEntitlementModalTitle").text("Edit leave entitlement");
                $("#leaveEntitlementSave").text("Save changes");
                $("#leaveEntitlementId").val(data.id);
                setSelectValue("#leaveEntitlementEmployee", data.employeeId);
                setSelectValue("#leaveEntitlementType", data.leaveTypeId);
                setSelectValue("#leaveEntitlementYear", String(data.leaveYear));
                $("#leaveEntitlementDays").val(data.entitledDays);
                $("#leaveEntitlementRemarks").val(data.remarks || "");
                App.openModal($("#leaveEntitlementModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " - " +
                (data.leaveTypeName || "leave") + " (" + data.leaveYear + ")";
            $("#deleteLeaveEntitlementName").text(name);
            $("#deleteLeaveEntitlementError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveEntitlementModal"));
        }

        $("#leaveEntitlementFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveEntitlementReset").on("click", function () {
            setSelectValue("#leaveEntitlementFilterYear", "");
            setSelectValue("#leaveEntitlementFilterEmployee", "");
            setSelectValue("#leaveEntitlementFilterType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveEntitlementId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#leaveEntitlementEmployee").val(),
                LeaveTypeId: $("#leaveEntitlementType").val(),
                LeaveYear: $("#leaveEntitlementYear").val() || 0,
                EntitledDays: $("#leaveEntitlementDays").val() || 0,
                Remarks: $("#leaveEntitlementRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveEntitlementSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveEntitlementModal"));
                    toast("success", response.message || (isEdit ? "Leave entitlement updated." : "Leave entitlement created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave entitlements.");
                    } else {
                        toast("error", "Unable to save the leave entitlement.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveEntitlement").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveEntitlementError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveEntitlementModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave entitlement deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveEntitlementError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave entitlements.");
                    } else {
                        toast("error", "Unable to delete the leave entitlement.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New entitlement</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave entitlement",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveEntitlementGrid", {
            title: "Leave Entitlements",
            exportFileName: "leave-entitlements.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () {
                        toast("error", "Failed to load leave entitlements.");
                    });
            },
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
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) + "</div>"
                                : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 130 },
                { field: "leaveYear", headerName: "Leave year", flex: 0.55, minWidth: 85 },
                {
                    field: "entitledDays",
                    headerName: "Entitled days",
                    flex: 0.75,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.4,
                    minWidth: 150,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) {
                        return (data.employeeName || "employee") + " entitlement";
                    }
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
