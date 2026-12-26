/* =========================================================
 * HRM Employee Biometric Mapping
 * Maps device biometric IDs to employees for automatic punch matching.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeBiometricMapping.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeBiometricMappingGrid");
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
                            toast("error", "Failed to load employee options.");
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

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load biometric mappings.");
                });
        }

        function resetForm() {
            const form = document.getElementById("employeeBiometricMappingForm");
            form.reset();
            $("#employeeBiometricMappingId").val("");
            App.fillSelect($("#employeeBiometricMappingEmployee"), employeeItems(), "Select employee");
            setSelectValue("#employeeBiometricMappingEmployee", "");
            App.clearFormErrors("#employeeBiometricMappingForm", "#employeeBiometricMappingFormError");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                $("#employeeBiometricMappingModalTitle").text("New biometric mapping");
                $("#employeeBiometricMappingSaveText").text("Save mapping");
                App.openModal($("#employeeBiometricMappingModal"));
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
                $("#employeeBiometricMappingModalTitle").text("Edit biometric mapping");
                $("#employeeBiometricMappingSaveText").text("Save changes");
                $("#employeeBiometricMappingId").val(data.id);
                setSelectValue("#employeeBiometricMappingEmployee", data.employeeId);
                $("#employeeBiometricMappingBiometricId").val(data.biometricId || "");
                $("#employeeBiometricMappingRemarks").val(data.remarks || "");
                App.openModal($("#employeeBiometricMappingModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteEmployeeBiometricMappingName").text(
                (data.employeeNo ? data.employeeNo + " - " : "") + (data.biometricId || "")
            );
            $("#deleteEmployeeBiometricMappingError").prop("hidden", true).text("");
            App.openModal($("#deleteEmployeeBiometricMappingModal"));
        }

        $("#employeeBiometricMappingForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#employeeBiometricMappingForm", "#employeeBiometricMappingFormError");

            const id = $("#employeeBiometricMappingId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#employeeBiometricMappingEmployee").val(),
                BiometricId: $("#employeeBiometricMappingBiometricId").val(),
                Remarks: $("#employeeBiometricMappingRemarks").val() || null,
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#employeeBiometricMappingSave").prop("disabled", true);
            $("#employeeBiometricMappingSaveText").text("Saving...");

            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#employeeBiometricMappingModal"));
                    toast("success", response.message || "Biometric mapping saved.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(
                            xhr.responseJSON,
                            "#employeeBiometricMappingForm",
                            "#employeeBiometricMappingFormError"
                        );
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save biometric mappings.");
                    } else {
                        toast("error", "Unable to save the biometric mapping.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                    $("#employeeBiometricMappingSaveText").text(isEdit ? "Save changes" : "Save mapping");
                });
        });

        $("#confirmDeleteEmployeeBiometricMapping").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteEmployeeBiometricMappingError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteEmployeeBiometricMappingModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Biometric mapping deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteEmployeeBiometricMappingError")
                            .text(xhr.responseJSON.message)
                            .prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete biometric mappings.");
                    } else {
                        toast("error", "Unable to delete the biometric mapping.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New mapping</span>",
                className: "cg-btn cg-btn-primary",
                title: "Map a biometric ID to an employee",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeBiometricMappingGrid", {
            title: "Employee Biometric Mappings",
            exportFileName: "employee-biometric-mappings.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.7,
                    minWidth: 210,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        return "<strong>" + App.escapeHtml(d.employeeName) + "</strong>" +
                            (d.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(d.employeeNo) + "</div>"
                                : "");
                    }
                },
                {
                    field: "biometricId",
                    headerName: "Biometric ID",
                    flex: 1,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.toneBadge(params.data.biometricId, "info")
                            : "";
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.5,
                    minWidth: 180,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "lastModificationTime",
                    headerName: "Updated",
                    flex: 1,
                    minWidth: 150,
                    valueGetter: function (params) {
                        return params.data
                            ? (params.data.lastModificationTime || params.data.creationTime)
                            : null;
                    },
                    valueFormatter: function (params) {
                        return params.value
                            ? App.formatDate(params.value) + " " + App.formatTime(params.value)
                            : "-";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });
    });
})(window.jQuery);
