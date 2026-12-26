/* =========================================================
 * HRM Office Time Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OfficeTimeSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OfficeTimeSetupGrid");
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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load office time setups.");
                });
        }

        function timeInputValue(value) {
            if (!value) {
                return "";
            }
            const text = String(value);
            return text.length >= 5 ? text.substring(0, 5) : text;
        }

        function formatTimeLabel(value) {
            if (!value) {
                return "-";
            }
            const parts = String(value).split(":");
            if (parts.length < 2) {
                return String(value);
            }
            let hour = parseInt(parts[0], 10);
            if (isNaN(hour)) {
                return String(value);
            }
            const minute = parts[1];
            const suffix = hour >= 12 ? "PM" : "AM";
            hour = hour % 12;
            if (hour === 0) {
                hour = 12;
            }
            return hour + ":" + minute + " " + suffix;
        }

        function resetForm() {
            const form = document.getElementById("officeTimeSetupForm");
            form.reset();
            $("#officeTimeSetupId").val("");
            $("#officeTimeSetupStart").val("09:00");
            $("#officeTimeSetupEnd").val("18:00");
            $("#officeTimeSetupBreak").val("0");
            $("#officeTimeSetupLateGrace").val("0");
            $("#officeTimeSetupEarlyGrace").val("0");
            $("#officeTimeSetupStandardHours").val("8");
            $("#officeTimeSetupHalfDayHours").val("4");
            $("#officeTimeSetupOvertimeAfter").val("0");
            $("#officeTimeSetupOvertimeEnabled").prop("checked", false);
            $("#officeTimeSetupIsDefault").prop("checked", false);
            $("#officeTimeSetupIsActive").prop("checked", true);
            App.clearFormErrors("#officeTimeSetupForm");
        }

        function openCreateModal() {
            resetForm();
            $("#officeTimeSetupModalTitle").text("New office time setup");
            $("#officeTimeSetupSaveText").text("Create setup");
            App.openModal($("#officeTimeSetupModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#officeTimeSetupModalTitle").text("Edit office time setup");
            $("#officeTimeSetupSaveText").text("Save changes");
            $("#officeTimeSetupId").val(data.id);
            $("#officeTimeSetupName").val(data.name || "");
            $("#officeTimeSetupCode").val(data.code || "");
            $("#officeTimeSetupStart").val(timeInputValue(data.startTime));
            $("#officeTimeSetupEnd").val(timeInputValue(data.endTime));
            $("#officeTimeSetupBreak").val(data.breakMinutes);
            $("#officeTimeSetupLateGrace").val(data.lateGraceMinutes);
            $("#officeTimeSetupEarlyGrace").val(data.earlyGraceMinutes);
            $("#officeTimeSetupStandardHours").val(data.standardWorkHours);
            $("#officeTimeSetupHalfDayHours").val(data.halfDayHours);
            $("#officeTimeSetupOvertimeAfter").val(data.overtimeAfterMinutes);
            $("#officeTimeSetupOvertimeEnabled").prop("checked", data.overtimeEnabled === true);
            $("#officeTimeSetupIsDefault").prop("checked", data.isDefault === true);
            $("#officeTimeSetupDescription").val(data.description || "");
            $("#officeTimeSetupIsActive").prop("checked", data.isActive === true);
            App.openModal($("#officeTimeSetupModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteOfficeTimeSetupName").text(data.name || "this office time setup");
            $("#deleteOfficeTimeSetupError").prop("hidden", true).text("");
            App.openModal($("#deleteOfficeTimeSetupModal"));
        }

        $("#officeTimeSetupForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#officeTimeSetupForm");

            const id = $("#officeTimeSetupId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#officeTimeSetupName").val(),
                Code: $("#officeTimeSetupCode").val(),
                StartTime: $("#officeTimeSetupStart").val(),
                EndTime: $("#officeTimeSetupEnd").val(),
                BreakMinutes: $("#officeTimeSetupBreak").val() || 0,
                LateGraceMinutes: $("#officeTimeSetupLateGrace").val() || 0,
                EarlyGraceMinutes: $("#officeTimeSetupEarlyGrace").val() || 0,
                StandardWorkHours: $("#officeTimeSetupStandardHours").val(),
                HalfDayHours: $("#officeTimeSetupHalfDayHours").val(),
                OvertimeEnabled: $("#officeTimeSetupOvertimeEnabled").is(":checked"),
                OvertimeAfterMinutes: $("#officeTimeSetupOvertimeAfter").val() || 0,
                IsDefault: $("#officeTimeSetupIsDefault").is(":checked"),
                Description: $("#officeTimeSetupDescription").val(),
                IsActive: $("#officeTimeSetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#officeTimeSetupSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#officeTimeSetupModal"));
                    toast("success", response.message || (isEdit ? "Office time setup updated." : "Office time setup created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#officeTimeSetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save office time setups.");
                    } else {
                        toast("error", "Unable to save the office time setup.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteOfficeTimeSetup").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteOfficeTimeSetupError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteOfficeTimeSetupModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Office time setup deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteOfficeTimeSetupError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete office time setups.");
                    } else {
                        toast("error", "Unable to delete the office time setup.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New office time</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an office time setup",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("OfficeTimeSetupGrid", {
            title: "Office Time Setup",
            exportFileName: "office-time-setups.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Office Time",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + desc;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    colId: "officeHours",
                    headerName: "Office Hours",
                    flex: 1.1,
                    minWidth: 150,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return formatTimeLabel(params.data.startTime) + " - " + formatTimeLabel(params.data.endTime);
                    }
                },
                {
                    field: "breakMinutes",
                    headerName: "Break",
                    flex: 0.7,
                    minWidth: 90,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    colId: "grace",
                    headerName: "Grace (Late / Early)",
                    flex: 1,
                    minWidth: 140,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return (params.data.lateGraceMinutes || 0) + " / " + (params.data.earlyGraceMinutes || 0) + " min";
                    }
                },
                {
                    colId: "workHours",
                    headerName: "Standard / Half Day",
                    flex: 1,
                    minWidth: 140,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return (params.data.standardWorkHours || 0) + " / " + (params.data.halfDayHours || 0) + " h";
                    }
                },
                {
                    field: "isDefault",
                    headerName: "Default",
                    flex: 0.7,
                    minWidth: 90,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data && params.data.isDefault
                            ? App.toneBadge("Default", "info")
                            : "";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.data.isActive) : "";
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
