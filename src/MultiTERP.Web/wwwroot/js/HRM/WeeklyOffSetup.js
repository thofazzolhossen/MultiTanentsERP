/* =========================================================
 * HRM Weekly Off Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("WeeklyOffSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("WeeklyOffSetupGrid");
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
                    toast("error", "Failed to load weekly off setups.");
                });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("weeklyOffSetupForm");
            form.reset();
            $("#weeklyOffSetupId").val("");
            setDateValue("#weeklyOffSetupEffectiveFrom", "");
            $("#weeklyOffSetupIsActive").prop("checked", true);
            $(".weekly-off-day").prop("checked", false);
            App.clearFormErrors("#weeklyOffSetupForm");
        }

        function openCreateModal() {
            resetForm();
            $("#weeklyOffSetupModalTitle").text("New weekly off setup");
            $("#weeklyOffSetupSaveText").text("Create setup");
            App.openModal($("#weeklyOffSetupModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#weeklyOffSetupModalTitle").text("Edit weekly off setup");
            $("#weeklyOffSetupSaveText").text("Save changes");
            $("#weeklyOffSetupId").val(data.id);
            $("#weeklyOffSetupName").val(data.name || "");
            $("#weeklyOffSetupCode").val(data.code || "");
            setDateValue("#weeklyOffSetupEffectiveFrom", App.isoDate(data.effectiveFrom));
            $("#weeklyOffSetupDescription").val(data.description || "");
            $("#weeklyOffSetupIsActive").prop("checked", data.isActive === true);

            const days = (data.days || []).map(function (d) {
                return String(d).toLowerCase();
            });
            $(".weekly-off-day").each(function () {
                $(this).prop("checked", days.indexOf(String(this.value).toLowerCase()) !== -1);
            });
            App.openModal($("#weeklyOffSetupModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteWeeklyOffSetupName").text(data.name || "this setup");
            $("#deleteWeeklyOffSetupError").prop("hidden", true).text("");
            App.openModal($("#deleteWeeklyOffSetupModal"));
        }

        $("#weeklyOffSetupForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#weeklyOffSetupForm");

            const id = $("#weeklyOffSetupId").val();
            const isEdit = Boolean(id);
            const days = [];
            $(".weekly-off-day:checked").each(function () {
                days.push(this.value);
            });

            const payload = {
                Name: $("#weeklyOffSetupName").val(),
                Code: $("#weeklyOffSetupCode").val(),
                EffectiveFrom: $("#weeklyOffSetupEffectiveFrom").val() || null,
                Description: $("#weeklyOffSetupDescription").val(),
                IsActive: $("#weeklyOffSetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            days.forEach(function (day, index) {
                payload["Days[" + index + "]"] = day;
            });

            const $saveButton = $("#weeklyOffSetupSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#weeklyOffSetupModal"));
                    toast("success", response.message || (isEdit ? "Weekly off setup updated." : "Weekly off setup created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#weeklyOffSetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save weekly off setups.");
                    } else {
                        toast("error", "Unable to save the weekly off setup.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteWeeklyOffSetup").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteWeeklyOffSetupError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteWeeklyOffSetupModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Weekly off setup deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteWeeklyOffSetupError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete weekly off setups.");
                    } else {
                        toast("error", "Unable to delete the weekly off setup.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New weekly off</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a weekly off setup",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("WeeklyOffSetupGrid", {
            title: "Weekly Off Setups",
            exportFileName: "weekly-off-setups.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Setup",
                    flex: 1.7,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>";
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    headerName: "Weekly Off Days",
                    flex: 2.2,
                    minWidth: 240,
                    colId: "days",
                    valueGetter: function (params) {
                        return (params.data.days || []).join(", ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const days = params.data.days || [];
                        if (days.length === 0) {
                            return "-";
                        }
                        return days.map(function (day) {
                            return '<span class="badge badge-muted">' + App.escapeHtml(day) + "</span>";
                        }).join(" ");
                    }
                },
                {
                    field: "effectiveFrom",
                    headerName: "Effective From",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value ? App.formatDate(App.dateOnly(params.value)) : "-";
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
