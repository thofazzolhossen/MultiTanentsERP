/* =========================================================
 * HRM Attendance Policy
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendancePolicy.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendancePolicyGrid");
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
                    toast("error", "Failed to load attendance policies.");
                });
        }

        function resetForm() {
            const form = document.getElementById("attendancePolicyForm");
            form.reset();
            $("#attendancePolicyId").val("");
            $("#attendancePolicyStandardHours").val("8");
            $("#attendancePolicyHalfDayHours").val("4");
            $("#attendancePolicyLateGrace").val("0");
            $("#attendancePolicyEarlyGrace").val("0");
            $("#attendancePolicyOvertimeAfter").val("0");
            $("#attendancePolicyIsDefault").prop("checked", false);
            $("#attendancePolicyIsActive").prop("checked", true);
            App.clearFormErrors("#attendancePolicyForm");
        }

        function openCreateModal() {
            resetForm();
            $("#attendancePolicyModalTitle").text("New attendance policy");
            $("#attendancePolicySaveText").text("Create policy");
            App.openModal($("#attendancePolicyModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#attendancePolicyModalTitle").text("Edit attendance policy");
            $("#attendancePolicySaveText").text("Save changes");
            $("#attendancePolicyId").val(data.id);
            $("#attendancePolicyName").val(data.name || "");
            $("#attendancePolicyCode").val(data.code || "");
            $("#attendancePolicyStandardHours").val(data.standardWorkHours);
            $("#attendancePolicyHalfDayHours").val(data.halfDayHours);
            $("#attendancePolicyLateGrace").val(data.lateGraceMinutes);
            $("#attendancePolicyEarlyGrace").val(data.earlyLeavingGraceMinutes);
            $("#attendancePolicyOvertimeEnabled").prop("checked", data.overtimeEnabled === true);
            $("#attendancePolicyOvertimeAfter").val(data.overtimeAfterMinutes);
            $("#attendancePolicyDescription").val(data.description || "");
            $("#attendancePolicyIsDefault").prop("checked", data.isDefault === true);
            $("#attendancePolicyIsActive").prop("checked", data.isActive === true);
            App.openModal($("#attendancePolicyModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteAttendancePolicyName").text(data.name || "this policy");
            $("#deleteAttendancePolicyError").prop("hidden", true).text("");
            App.openModal($("#deleteAttendancePolicyModal"));
        }

        $("#attendancePolicyForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#attendancePolicyForm");

            const id = $("#attendancePolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#attendancePolicyName").val(),
                Code: $("#attendancePolicyCode").val(),
                Description: $("#attendancePolicyDescription").val(),
                LateGraceMinutes: $("#attendancePolicyLateGrace").val() || 0,
                EarlyLeavingGraceMinutes: $("#attendancePolicyEarlyGrace").val() || 0,
                StandardWorkHours: $("#attendancePolicyStandardHours").val(),
                HalfDayHours: $("#attendancePolicyHalfDayHours").val(),
                OvertimeEnabled: $("#attendancePolicyOvertimeEnabled").is(":checked"),
                OvertimeAfterMinutes: $("#attendancePolicyOvertimeAfter").val() || 0,
                IsDefault: $("#attendancePolicyIsDefault").is(":checked"),
                IsActive: $("#attendancePolicyIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#attendancePolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#attendancePolicyModal"));
                    toast("success", response.message || (isEdit ? "Attendance policy updated." : "Attendance policy created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#attendancePolicyForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save attendance policies.");
                    } else {
                        toast("error", "Unable to save the attendance policy.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteAttendancePolicy").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteAttendancePolicyError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteAttendancePolicyModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Attendance policy deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteAttendancePolicyError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete attendance policies.");
                    } else {
                        toast("error", "Unable to delete the attendance policy.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New policy</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an attendance policy",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("AttendancePolicyGrid", {
            title: "Attendance Policies",
            exportFileName: "attendance-policies.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Policy",
                    flex: 1.8,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = params.data.isDefault
                            ? ' <span class="badge badge-info">Default</span>'
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + badge;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    field: "standardWorkHours",
                    headerName: "Work Hours",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return App.formatQty(params.value) + " h";
                    }
                },
                {
                    field: "halfDayHours",
                    headerName: "Half Day",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return App.formatQty(params.value) + " h";
                    }
                },
                {
                    field: "lateGraceMinutes",
                    headerName: "Late Grace",
                    flex: 0.8,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "earlyLeavingGraceMinutes",
                    headerName: "Early Grace",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "overtimeEnabled",
                    headerName: "Overtime",
                    flex: 0.9,
                    minWidth: 120,
                    filter: false,
                    valueGetter: function (params) {
                        return params.data && params.data.overtimeEnabled ? "Yes" : "No";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.overtimeEnabled
                            ? "After " + (params.data.overtimeAfterMinutes || 0) + " min"
                            : "Disabled";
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
