/* =========================================================
 * HRM Grace Time Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("GraceTimeSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("GraceTimeSetupGrid");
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
                    toast("error", "Failed to load grace time setups.");
                });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("graceTimeSetupForm");
            form.reset();
            $("#graceTimeSetupId").val("");
            $("#graceTimeSetupType").val("LateArrival");
            $("#graceTimeSetupMinutes").val("10");
            $("#graceTimeSetupMaxOccurrences").val("0");
            setDateValue("#graceTimeSetupEffectiveFrom", App.localTodayIso());
            $("#graceTimeSetupIsActive").prop("checked", true);
            App.clearFormErrors("#graceTimeSetupForm");
        }

        function openCreateModal() {
            resetForm();
            $("#graceTimeSetupModalTitle").text("New grace time setup");
            $("#graceTimeSetupSaveText").text("Create setup");
            App.openModal($("#graceTimeSetupModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#graceTimeSetupModalTitle").text("Edit grace time setup");
            $("#graceTimeSetupSaveText").text("Save changes");
            $("#graceTimeSetupId").val(data.id);
            $("#graceTimeSetupName").val(data.name || "");
            $("#graceTimeSetupCode").val(data.code || "");
            $("#graceTimeSetupType").val(data.graceType || "LateArrival");
            $("#graceTimeSetupMinutes").val(data.graceMinutes);
            $("#graceTimeSetupMaxOccurrences").val(data.maxOccurrencesPerMonth);
            setDateValue("#graceTimeSetupEffectiveFrom", App.isoDate(data.effectiveFrom));
            $("#graceTimeSetupDescription").val(data.description || "");
            $("#graceTimeSetupIsActive").prop("checked", data.isActive === true);
            App.openModal($("#graceTimeSetupModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteGraceTimeSetupName").text(data.name || "this grace time setup");
            $("#deleteGraceTimeSetupError").prop("hidden", true).text("");
            App.openModal($("#deleteGraceTimeSetupModal"));
        }

        $("#graceTimeSetupForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#graceTimeSetupForm");

            const id = $("#graceTimeSetupId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#graceTimeSetupName").val(),
                Code: $("#graceTimeSetupCode").val(),
                GraceType: $("#graceTimeSetupType").val(),
                GraceMinutes: $("#graceTimeSetupMinutes").val(),
                MaxOccurrencesPerMonth: $("#graceTimeSetupMaxOccurrences").val() || 0,
                EffectiveFrom: $("#graceTimeSetupEffectiveFrom").val(),
                Description: $("#graceTimeSetupDescription").val(),
                IsActive: $("#graceTimeSetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#graceTimeSetupSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#graceTimeSetupModal"));
                    toast("success", response.message || (isEdit ? "Grace time setup updated." : "Grace time setup created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#graceTimeSetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save grace time setups.");
                    } else {
                        toast("error", "Unable to save the grace time setup.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteGraceTimeSetup").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteGraceTimeSetupError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteGraceTimeSetupModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Grace time setup deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteGraceTimeSetupError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete grace time setups.");
                    } else {
                        toast("error", "Unable to delete the grace time setup.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function graceTypeLabel(type) {
            const labels = { LateArrival: "Late arrival", EarlyLeaving: "Early leaving", Both: "Both" };
            return labels[type] || type;
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New grace setup</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a grace time setup",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("GraceTimeSetupGrid", {
            title: "Grace Time Setup",
            exportFileName: "grace-time-setups.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Setup",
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
                    field: "graceType",
                    headerName: "Grace Type",
                    flex: 1,
                    minWidth: 120,
                    valueGetter: function (params) {
                        return params.data ? graceTypeLabel(params.data.graceType) : "";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(graceTypeLabel(params.data.graceType), "info");
                    }
                },
                {
                    field: "graceMinutes",
                    headerName: "Grace",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " min";
                    }
                },
                {
                    field: "maxOccurrencesPerMonth",
                    headerName: "Monthly Limit",
                    flex: 0.9,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return params.value > 0 ? params.value + " / month" : "Unlimited";
                    }
                },
                {
                    field: "effectiveFrom",
                    headerName: "Effective From",
                    flex: 1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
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
