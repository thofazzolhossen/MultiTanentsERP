/* =========================================================
 * Lead Stage History
 * Append-only stage changes with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeadStageHistories.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeadStageHistoriesGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();

        const icons = window.AppIcons;

        let grid = null;
        let optionsPromise = null;
        let pendingDelete = null;

        const toast = App.toast;

        const makeUrl = App.makeUrl;

        const ajax = App.ajax;

        const fillSelect = App.fillSelect;

        function loadOptions() {
            if (!optionsPromise) {
                const request = ajax({ url: config.optionsUrl, method: "GET" })
                    .then(function (data) {
                        fillSelect($("#historyLeadId"), data.leads, "Select lead");
                        fillSelect($("#historyOldStageId"), data.stages, "No previous stage");
                        fillSelect($("#historyNewStageId"), data.stages, "Select new stage");
                        return data;
                    });

                request.fail(function () {
                    optionsPromise = null;
                    toast("error", "Failed to load stage history options.");
                });

                optionsPromise = request;
            }

            return optionsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load stage history.");
                });
        }

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#leadStageHistoryForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#leadStageHistoryForm");
        };

        function resetForm() {
            const form = document.getElementById("leadStageHistoryForm");
            form.reset();
            clearFormErrors();
        }

        function openCreateModal() {
            loadOptions().done(function () {
                resetForm();
                openModal($("#leadStageHistoryModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteLeadStageHistoryName").text(data.leadName || "this lead");
            openModal($("#deleteLeadStageHistoryModal"));
        }

        $("#leadStageHistoryForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const payload = {
                LeadId: $("#historyLeadId").val(),
                OldStageId: $("#historyOldStageId").val() || null,
                NewStageId: $("#historyNewStageId").val(),
                Remarks: $("#historyRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#leadStageHistorySave").prop("disabled", true);
            ajax({
                url: config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#leadStageHistoryModal"));
                    toast("success", response.message || "Stage history entry created.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to create stage history.");
                    } else {
                        toast("error", "Unable to create the stage history entry.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeadStageHistory").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#deleteLeadStageHistoryModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Stage history entry deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete stage history.");
                    } else {
                        toast("error", "Unable to delete the stage history entry.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New history entry</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a stage history entry",
                onClick: openCreateModal
            });
        }

        loadOptions();

        grid = window.initGrid("LeadStageHistoriesGrid", {
            title: "Lead Stage History",
            exportFileName: "lead-stage-history.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "leadName",
                    headerName: "Lead",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        return params.data
                            ? "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>"
                            : "";
                    }
                },
                {
                    field: "oldStageName",
                    headerName: "Previous stage",
                    flex: 1,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "newStageName",
                    headerName: "New stage",
                    flex: 1,
                    minWidth: 140
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 2.2,
                    minWidth: 240,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Changed at",
                    flex: 1.2,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data || !canDelete) {
                            return params.data ? '<span class="muted">-</span>' : "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        const deleteButton = document.createElement("button");
                        deleteButton.type = "button";
                        deleteButton.className = "icon-btn icon-btn-delete";
                        deleteButton.title = "Delete stage change for " + params.data.leadName;
                        deleteButton.setAttribute("aria-label", "Delete stage change for " + params.data.leadName);
                        deleteButton.innerHTML = icons.trash;
                        deleteButton.addEventListener("click", function () {
                            openDeleteModal(params.data);
                        });
                        wrap.appendChild(deleteButton);

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
