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
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();

        const icons = {
            add: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 2.25a.75.75 0 0 1 .75.75v4.25H13a.75.75 0 0 1 0 1.5H8.75V13a.75.75 0 0 1-1.5 0V8.75H3a.75.75 0 0 1 0-1.5h4.25V3A.75.75 0 0 1 8 2.25Z"/></svg>',
            trash: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M6.5 1.75h3a.75.75 0 0 1 .75.75v.75h2.25a.75.75 0 0 1 0 1.5h-.3l-.63 8.2A1.75 1.75 0 0 1 9.83 14.5H6.17a1.75 1.75 0 0 1-1.74-1.55l-.63-8.2h-.3a.75.75 0 0 1 0-1.5h2.25V2.5a.75.75 0 0 1 .75-.75Zm-1.25 3h5.5l-.61 7.9a.25.25 0 0 1-.25.22H6.17a.25.25 0 0 1-.25-.22l-.67-7.9Z"/></svg>'
        };

        let grid = null;
        let optionsPromise = null;
        let pendingDelete = null;
        let lastFocusedElement = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function makeUrl(template, id) {
            return String(template || "").replace("__id__", encodeURIComponent(id));
        }

        function ajax(options) {
            return $.ajax($.extend({
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }, options));
        }

        function fillSelect($select, items, placeholder) {
            $select.empty();
            $select.append($("<option>").val("").text(placeholder));

            (items || []).forEach(function (item) {
                $select.append($("<option>").val(item.id).text(item.name));
            });
        }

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

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("select, input:not([type=hidden]), textarea").first();
                ($field.length ? $field : $modal.find("button").first()).trigger("focus");
            }, 30);
        }

        function closeModal($modal) {
            $modal.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }

            if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
                lastFocusedElement.focus();
                lastFocusedElement = null;
            }
        }

        function clearFormErrors() {
            $("#leadStageHistoryFormError").prop("hidden", true).text("");
            $("#leadStageHistoryForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#leadStageHistoryFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const $target = $('#leadStageHistoryForm [data-field-error="' + field + '"]');

                    if ($target.length) {
                        $target.text(text);
                        if (!firstInvalid) {
                            firstInvalid = $target.closest(".field").find("input, textarea, select").first();
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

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

        $("[data-modal-close]").on("click", function () {
            closeModal($(this).closest(".modal"));
        });

        $(".modal").on("mousedown", function (event) {
            if (event.target === this) {
                closeModal($(this));
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape") {
                const $open = $(".modal.is-open").last();
                if ($open.length) {
                    closeModal($open);
                }
            }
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
