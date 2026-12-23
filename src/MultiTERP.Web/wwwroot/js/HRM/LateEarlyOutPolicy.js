/* =========================================================
 * HRM Late & Early Out Policy
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LateEarlyOutPolicy.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LateEarlyOutPolicyGrid");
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
                    toast("error", "Failed to load late & early out policies.");
                });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("lateEarlyOutPolicyForm");
            form.reset();
            $("#lateEarlyOutPolicyId").val("");
            $("#lateEarlyOutPolicyLateAfter").val("10");
            $("#lateEarlyOutPolicyEarlyBefore").val("10");
            $("#lateEarlyOutPolicyLateHalfDay").val("3");
            $("#lateEarlyOutPolicyLateFullDay").val("6");
            $("#lateEarlyOutPolicyEarlyHalfDay").val("3");
            $("#lateEarlyOutPolicyEarlyFullDay").val("6");
            setDateValue("#lateEarlyOutPolicyEffectiveFrom", App.localTodayIso());
            $("#lateEarlyOutPolicyDeductionEnabled").prop("checked", true);
            $("#lateEarlyOutPolicyIsActive").prop("checked", true);
            App.clearFormErrors("#lateEarlyOutPolicyForm");
        }

        function openCreateModal() {
            resetForm();
            $("#lateEarlyOutPolicyModalTitle").text("New late & early out policy");
            $("#lateEarlyOutPolicySaveText").text("Create policy");
            App.openModal($("#lateEarlyOutPolicyModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#lateEarlyOutPolicyModalTitle").text("Edit late & early out policy");
            $("#lateEarlyOutPolicySaveText").text("Save changes");
            $("#lateEarlyOutPolicyId").val(data.id);
            $("#lateEarlyOutPolicyName").val(data.name || "");
            $("#lateEarlyOutPolicyCode").val(data.code || "");
            $("#lateEarlyOutPolicyLateAfter").val(data.lateAfterMinutes);
            $("#lateEarlyOutPolicyEarlyBefore").val(data.earlyOutBeforeMinutes);
            $("#lateEarlyOutPolicyLateHalfDay").val(data.lateMarksForHalfDay);
            $("#lateEarlyOutPolicyLateFullDay").val(data.lateMarksForFullDay);
            $("#lateEarlyOutPolicyEarlyHalfDay").val(data.earlyOutMarksForHalfDay);
            $("#lateEarlyOutPolicyEarlyFullDay").val(data.earlyOutMarksForFullDay);
            setDateValue("#lateEarlyOutPolicyEffectiveFrom", App.isoDate(data.effectiveFrom));
            $("#lateEarlyOutPolicyDescription").val(data.description || "");
            $("#lateEarlyOutPolicyDeductionEnabled").prop("checked", data.deductionEnabled === true);
            $("#lateEarlyOutPolicyIsActive").prop("checked", data.isActive === true);
            App.openModal($("#lateEarlyOutPolicyModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteLateEarlyOutPolicyName").text(data.name || "this policy");
            $("#deleteLateEarlyOutPolicyError").prop("hidden", true).text("");
            App.openModal($("#deleteLateEarlyOutPolicyModal"));
        }

        $("#lateEarlyOutPolicyForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#lateEarlyOutPolicyForm");

            const id = $("#lateEarlyOutPolicyId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#lateEarlyOutPolicyName").val(),
                Code: $("#lateEarlyOutPolicyCode").val(),
                LateAfterMinutes: $("#lateEarlyOutPolicyLateAfter").val() || 0,
                EarlyOutBeforeMinutes: $("#lateEarlyOutPolicyEarlyBefore").val() || 0,
                LateMarksForHalfDay: $("#lateEarlyOutPolicyLateHalfDay").val(),
                LateMarksForFullDay: $("#lateEarlyOutPolicyLateFullDay").val(),
                EarlyOutMarksForHalfDay: $("#lateEarlyOutPolicyEarlyHalfDay").val(),
                EarlyOutMarksForFullDay: $("#lateEarlyOutPolicyEarlyFullDay").val(),
                DeductionEnabled: $("#lateEarlyOutPolicyDeductionEnabled").is(":checked"),
                EffectiveFrom: $("#lateEarlyOutPolicyEffectiveFrom").val(),
                Description: $("#lateEarlyOutPolicyDescription").val(),
                IsActive: $("#lateEarlyOutPolicyIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#lateEarlyOutPolicySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#lateEarlyOutPolicyModal"));
                    toast("success", response.message || (isEdit ? "Late & early out policy updated." : "Late & early out policy created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#lateEarlyOutPolicyForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save late & early out policies.");
                    } else {
                        toast("error", "Unable to save the late & early out policy.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteLateEarlyOutPolicy").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteLateEarlyOutPolicyError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLateEarlyOutPolicyModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Late & early out policy deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLateEarlyOutPolicyError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete late & early out policies.");
                    } else {
                        toast("error", "Unable to delete the late & early out policy.");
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
                title: "Create a late & early out policy",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LateEarlyOutPolicyGrid", {
            title: "Late & Early Out Policies",
            exportFileName: "late-early-out-policies.csv",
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
                    field: "lateAfterMinutes",
                    headerName: "Late After",
                    flex: 0.9,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "earlyOutBeforeMinutes",
                    headerName: "Early Out Before",
                    flex: 0.9,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    colId: "lateMarks",
                    headerName: "Late Marks (Half / Full)",
                    flex: 1.2,
                    minWidth: 150,
                    filter: false,
                    valueGetter: function (params) {
                        return params.data
                            ? params.data.lateMarksForHalfDay + " / " + params.data.lateMarksForFullDay
                            : "";
                    }
                },
                {
                    colId: "earlyMarks",
                    headerName: "Early-out Marks (Half / Full)",
                    flex: 1.2,
                    minWidth: 165,
                    filter: false,
                    valueGetter: function (params) {
                        return params.data
                            ? params.data.earlyOutMarksForHalfDay + " / " + params.data.earlyOutMarksForFullDay
                            : "";
                    }
                },
                {
                    field: "deductionEnabled",
                    headerName: "Deduction",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.data.deductionEnabled ? "Enabled" : "Disabled";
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
