/* =========================================================
 * Customer Types
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("CustomerTypes.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("CustomerTypesGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();

        const icons = {
            add: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 2.25a.75.75 0 0 1 .75.75v4.25H13a.75.75 0 0 1 0 1.5H8.75V13a.75.75 0 0 1-1.5 0V8.75H3a.75.75 0 0 1 0-1.5h4.25V3A.75.75 0 0 1 8 2.25Z"/></svg>',
            edit: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M11.7 1.55a1.9 1.9 0 0 1 2.69 2.69l-8.2 8.2a.75.75 0 0 1-.33.19l-3 .8a.75.75 0 0 1-.92-.92l.8-3a.75.75 0 0 1 .19-.33l8.2-8.2Zm1.63 1.06a.4.4 0 0 0-.57 0l-.75.75 1.13 1.13.75-.75a.4.4 0 0 0 0-.57l-.56-.56ZM3.94 9.9l-.4 1.5 1.5-.4 6.38-6.38-1.1-1.1L3.94 9.9Z"/></svg>',
            trash: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M6.5 1.75h3a.75.75 0 0 1 .75.75v.75h2.25a.75.75 0 0 1 0 1.5h-.3l-.63 8.2A1.75 1.75 0 0 1 9.83 14.5H6.17a1.75 1.75 0 0 1-1.74-1.55l-.63-8.2h-.3a.75.75 0 0 1 0-1.5h2.25V2.5a.75.75 0 0 1 .75-.75Zm-1.25 3h5.5l-.61 7.9a.25.25 0 0 1-.25.22H6.17a.25.25 0 0 1-.25-.22l-.67-7.9Z"/></svg>'
        };

        let grid = null;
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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load customer types.");
                });
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]), textarea").first();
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
            $("#customerTypeFormError").prop("hidden", true).text("");
            $("#customerTypeForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#customerTypeFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const $target = $('#customerTypeForm [data-field-error="' + field + '"]');

                    if ($target.length) {
                        $target.text(text);
                        if (!firstInvalid) {
                            firstInvalid = $target.closest(".field").find("input, textarea").first();
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

        function resetForm() {
            const form = document.getElementById("customerTypeForm");
            form.reset();
            $("#customerTypeId").val("");
            $("#customerTypeActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#customerTypeModalTitle").text("New customer type");
            $("#customerTypeSaveText").text("Create customer type");
            openModal($("#customerTypeModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#customerTypeModalTitle").text("Edit customer type");
            $("#customerTypeSaveText").text("Save changes");
            $("#customerTypeId").val(data.id);
            $("#customerTypeName").val(data.name || "");
            $("#customerTypeDescription").val(data.description || "");
            $("#customerTypeActive").prop("checked", data.isActive === true);
            openModal($("#customerTypeModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteCustomerTypeName").text(data.name || "this customer type");
            openModal($("#deleteCustomerTypeModal"));
        }

        $("#customerTypeForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#customerTypeId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#customerTypeName").val(),
                Description: $("#customerTypeDescription").val(),
                IsActive: $("#customerTypeActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#customerTypeSave").prop("disabled", true);
            const request = ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            });

            request
                .done(function (response) {
                    closeModal($("#customerTypeModal"));
                    toast("success", response.message || (isEdit ? "Customer type updated." : "Customer type created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save customer types.");
                    } else {
                        toast("error", "Unable to save the customer type.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteCustomerType").on("click", function () {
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
                    closeModal($("#deleteCustomerTypeModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Customer type deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete customer types.");
                    } else {
                        toast("error", "Unable to delete the customer type.");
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
                html: icons.add + "<span>New customer type</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a customer type",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("CustomerTypesGrid", {
            title: "Customer types",
            exportFileName: "customer-types.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Name",
                    flex: 2,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        return params.data
                            ? "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>"
                            : "";
                    }
                },
                {
                    field: "description",
                    headerName: "Description",
                    flex: 3,
                    minWidth: 240,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 110,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.2,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return CommonGrid.dateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.8,
                    minWidth: 120,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit " + params.data.name;
                            editButton.setAttribute("aria-label", "Edit " + params.data.name);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditModal(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete " + params.data.name;
                            deleteButton.setAttribute("aria-label", "Delete " + params.data.name);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
