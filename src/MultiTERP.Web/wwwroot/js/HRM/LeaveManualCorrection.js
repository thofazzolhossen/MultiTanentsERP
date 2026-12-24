/* =========================================================
 * HRM Leave Manual Correction
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveManualCorrection.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveManualCorrectionGrid");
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
        const formSelector = "#leaveManualCorrectionForm";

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
            App.fillSelect($("#leaveManualCorrectionFilterYear"), yearItems(), "All years");
            App.fillSelect($("#leaveManualCorrectionFilterEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveManualCorrectionFilterType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveManualCorrectionEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveManualCorrectionLeaveType"), typeItems(), "Select leave type");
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
            const year = $("#leaveManualCorrectionFilterYear").val();
            const employeeId = $("#leaveManualCorrectionFilterEmployee").val();
            const leaveTypeId = $("#leaveManualCorrectionFilterType").val();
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
                    toast("error", "Failed to load manual corrections.");
                });
        }

        function resetForm() {
            document.getElementById("leaveManualCorrectionForm").reset();
            $("#leaveManualCorrectionId").val("");
            setSelectValue("#leaveManualCorrectionEmployee", "");
            setSelectValue("#leaveManualCorrectionLeaveType", "");
            $("#leaveManualCorrectionYear").val(String(new Date().getFullYear()));
            $("#leaveManualCorrectionBalance").val("");
            setDateValue("#leaveManualCorrectionDate", todayIso());
            $("#leaveManualCorrectionReason").val("");
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveManualCorrectionModalTitle").text("New manual correction");
                $("#leaveManualCorrectionSave").text("Save correction");
                App.openModal($("#leaveManualCorrectionModal"));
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
                $("#leaveManualCorrectionModalTitle").text("Edit manual correction");
                $("#leaveManualCorrectionSave").text("Save changes");
                $("#leaveManualCorrectionId").val(data.id);
                setSelectValue("#leaveManualCorrectionEmployee", data.employeeId);
                setSelectValue("#leaveManualCorrectionLeaveType", data.leaveTypeId);
                $("#leaveManualCorrectionYear").val(data.leaveYear);
                $("#leaveManualCorrectionBalance").val(data.correctedBalance);
                setDateValue("#leaveManualCorrectionDate", App.isoDate(data.correctionDate));
                $("#leaveManualCorrectionReason").val(data.reason || "");
                App.openModal($("#leaveManualCorrectionModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " - " +
                (data.leaveTypeName || "leave") + " (" + data.leaveYear + ")";
            $("#deleteLeaveManualCorrectionName").text(name);
            $("#deleteLeaveManualCorrectionError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveManualCorrectionModal"));
        }

        $("#leaveManualCorrectionFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveManualCorrectionReset").on("click", function () {
            setSelectValue("#leaveManualCorrectionFilterYear", "");
            setSelectValue("#leaveManualCorrectionFilterEmployee", "");
            setSelectValue("#leaveManualCorrectionFilterType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveManualCorrectionId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#leaveManualCorrectionEmployee").val(),
                LeaveTypeId: $("#leaveManualCorrectionLeaveType").val(),
                LeaveYear: $("#leaveManualCorrectionYear").val() || 0,
                CorrectedBalance: $("#leaveManualCorrectionBalance").val() || 0,
                CorrectionDate: $("#leaveManualCorrectionDate").val(),
                Reason: $("#leaveManualCorrectionReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveManualCorrectionSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveManualCorrectionModal"));
                    toast("success", response.message || (isEdit ? "Manual correction updated." : "Manual correction saved."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save manual corrections.");
                    } else {
                        toast("error", "Unable to save the manual correction.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveManualCorrection").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveManualCorrectionError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveManualCorrectionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Manual correction deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveManualCorrectionError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete manual corrections.");
                    } else {
                        toast("error", "Unable to delete the manual correction.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New correction</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a manual correction",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveManualCorrectionGrid", {
            title: "Manual Correction",
            exportFileName: "leave-manual-corrections.csv",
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
                    field: "previousBalance",
                    headerName: "Previous",
                    flex: 0.65,
                    minWidth: 90,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "correctedBalance",
                    headerName: "Corrected",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatQty(params.value); }
                },
                {
                    field: "adjustmentDays",
                    headerName: "Difference",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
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
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.5,
                    minWidth: 160,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "correctionDate",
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
                    nameGetter: function (data) { return data.employeeName || "correction"; }
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
