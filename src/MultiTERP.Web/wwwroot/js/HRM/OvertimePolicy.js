/* =========================================================
 * HRM Overtime Policy
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimePolicy.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimePolicyGrid");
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
                    toast("error", "Failed to load overtime policies.");
                });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("overtimePolicyForm");
            form.reset();
            $("#overtimePolicyId").val("");
            $("#overtimePolicyType").val("Weekday");
            $("#overtimePolicyMinimum").val("30");
            $("#overtimePolicyRounding").val("15");
            $("#overtimePolicyMultiplier").val("1.5");
            $("#overtimePolicyMaxPerDay").val("240");
            setDateValue("#overtimePolicyEffectiveFrom", App.localTodayIso());
            $("#overtimePolicyRequireApproval").prop("checked", false);
            $("#overtimePolicyIsDefault").prop("checked", false);
            $("#overtimePolicyIsActive").prop("checked", true);
            App.clearFormErrors("#overtimePolicyForm");
        }

        function openCreateModal() {
            resetForm();
            $("#overtimePolicyModalTitle").text("New overtime policy");
            $("#overtimePolicySaveText").text("Create policy");
            App.openModal($("#overtimePolicyModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#overtimePolicyModalTitle").text("Edit overtime policy");
            $("#overtimePolicySaveText").text("Save changes");
            $("#overtimePolicyId").val(data.id);
            $("#overtimePolicyName").val(data.name || "");
            $("#overtimePolicyCode").val(data.code || "");
            $("#overtimePolicyType").val(data.overtimeType || "Weekday");
            $("#overtimePolicyMinimum").val(data.minimumMinutes);
            $("#overtimePolicyRounding").val(data.roundingMinutes);
            $("#overtimePolicyMultiplier").val(data.rateMultiplier);
            $("#overtimePolicyMaxPerDay").val(data.maxMinutesPerDay);
            setDateValue("#overtimePolicyEffectiveFrom", App.isoDate(data.effectiveFrom));
            $("#overtimePolicyDescription").val(data.description || "");
            $("#overtimePolicyRequireApproval").prop("checked", data.requireApproval === true);
            $("#overtimePolicyIsDefault").prop("checked", data.isDefault === true);
            $("#overtimePolicyIsActive").prop("checked", data.isActive === true);
            App.openModal($("#overtimePolicyModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteOvertimePolicyName").text(data.name || "this policy");
            $("#deleteOvertimePolicyError").prop("hidden", true).text("");
            App.openModal($("#deleteOvertimePolicyModal"));
        }

        $("#overtimePolicyForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#overtimePolicyForm");

            const id = $("#overtimePolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#overtimePolicyName").val(),
                Code: $("#overtimePolicyCode").val(),
                OvertimeType: $("#overtimePolicyType").val(),
                MinimumMinutes: $("#overtimePolicyMinimum").val() || 0,
                RoundingMinutes: $("#overtimePolicyRounding").val(),
                RateMultiplier: $("#overtimePolicyMultiplier").val(),
                MaxMinutesPerDay: $("#overtimePolicyMaxPerDay").val() || 0,
                RequireApproval: $("#overtimePolicyRequireApproval").is(":checked"),
                IsDefault: $("#overtimePolicyIsDefault").is(":checked"),
                EffectiveFrom: $("#overtimePolicyEffectiveFrom").val(),
                Description: $("#overtimePolicyDescription").val(),
                IsActive: $("#overtimePolicyIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#overtimePolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#overtimePolicyModal"));
                    toast("success", response.message || (isEdit ? "Overtime policy updated." : "Overtime policy created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#overtimePolicyForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save overtime policies.");
                    } else {
                        toast("error", "Unable to save the overtime policy.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteOvertimePolicy").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteOvertimePolicyError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteOvertimePolicyModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Overtime policy deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteOvertimePolicyError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete overtime policies.");
                    } else {
                        toast("error", "Unable to delete the overtime policy.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function typeLabel(type) {
            const labels = { Weekday: "Weekday", Weekend: "Weekend", Holiday: "Holiday", All: "All days" };
            return labels[type] || type;
        }

        function typeTone(type) {
            const tones = { Weekday: "info", Weekend: "warning", Holiday: "success", All: "muted" };
            return tones[type] || "muted";
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New policy</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an overtime policy",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("OvertimePolicyGrid", {
            title: "Overtime Policies",
            exportFileName: "overtime-policies.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Policy",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = params.data.isDefault
                            ? ' <span class="badge badge-info">Default</span>'
                            : "";
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + badge + desc;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    field: "overtimeType",
                    headerName: "Type",
                    flex: 0.9,
                    minWidth: 110,
                    valueGetter: function (params) {
                        return params.data ? typeLabel(params.data.overtimeType) : "";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(typeLabel(params.data.overtimeType), typeTone(params.data.overtimeType));
                    }
                },
                {
                    field: "minimumMinutes",
                    headerName: "Minimum",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "roundingMinutes",
                    headerName: "Rounding",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "rateMultiplier",
                    headerName: "Multiplier",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return App.formatQty(params.value) + "x";
                    }
                },
                {
                    field: "maxMinutesPerDay",
                    headerName: "Max / Day",
                    flex: 0.8,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return params.value > 0 ? params.value + " min" : "Unlimited";
                    }
                },
                {
                    field: "requireApproval",
                    headerName: "Approval",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.requireApproval ? "Required" : "Not required";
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
