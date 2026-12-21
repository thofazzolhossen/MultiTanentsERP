/* =========================================================
 * HRM Branch Setup
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("BranchSetup.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("BranchSetupGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();

        const icons = window.AppIcons;

        let grid = null;
        let pendingDelete = null;

        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load branches.");
                });
        }

        const openModal = App.openModal;
        const closeModal = App.closeModal;

        const clearFormErrors = function () {
            App.clearFormErrors("#branchForm");
        };

        const showFormErrors = function (response) {
            App.showFormErrors(response, "#branchForm");
        };

        function resetForm() {
            const form = document.getElementById("branchForm");
            form.reset();
            $("#branchId").val("");
            $("#branchIsHeadOffice").prop("checked", false);
            $("#branchIsActive").prop("checked", true);
            clearFormErrors();
        }

        function openCreateModal() {
            resetForm();
            $("#branchModalTitle").text("New branch");
            $("#branchSaveText").text("Create branch");
            openModal($("#branchModal"));
        }

        function openEditModal(data) {
            resetForm();
            $("#branchModalTitle").text("Edit branch");
            $("#branchSaveText").text("Save changes");
            $("#branchId").val(data.id);
            $("#branchName").val(data.name || "");
            $("#branchCode").val(data.code || "");
            $("#branchContactPerson").val(data.contactPerson || "");
            $("#branchPhone").val(data.phone || "");
            $("#branchEmail").val(data.email || "");
            $("#branchAddressLine1").val(data.addressLine1 || "");
            $("#branchAddressLine2").val(data.addressLine2 || "");
            $("#branchCity").val(data.city || "");
            $("#branchState").val(data.state || "");
            $("#branchPostalCode").val(data.postalCode || "");
            $("#branchCountry").val(data.country || "");
            $("#branchIsHeadOffice").prop("checked", data.isHeadOffice === true);
            $("#branchIsActive").prop("checked", data.isActive === true);
            openModal($("#branchModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteBranchName").text(data.name || "this branch");
            openModal($("#deleteBranchModal"));
        }

        $("#branchForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#branchId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#branchName").val(),
                Code: $("#branchCode").val(),
                ContactPerson: $("#branchContactPerson").val(),
                Phone: $("#branchPhone").val(),
                Email: $("#branchEmail").val(),
                AddressLine1: $("#branchAddressLine1").val(),
                AddressLine2: $("#branchAddressLine2").val(),
                City: $("#branchCity").val(),
                State: $("#branchState").val(),
                PostalCode: $("#branchPostalCode").val(),
                Country: $("#branchCountry").val(),
                IsHeadOffice: $("#branchIsHeadOffice").is(":checked"),
                IsActive: $("#branchIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#branchSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    closeModal($("#branchModal"));
                    toast("success", response.message || (isEdit ? "Branch updated." : "Branch created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save branches.");
                    } else {
                        toast("error", "Unable to save the branch.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteBranch").on("click", function () {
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
                    closeModal($("#deleteBranchModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Branch deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete branches.");
                    } else {
                        toast("error", "Unable to delete the branch.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New branch</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a branch",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("BranchSetupGrid", {
            title: "Branches",
            exportFileName: "branches.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Branch",
                    flex: 2,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const headOffice = params.data.isHeadOffice
                            ? ' <span class="badge badge-tenant">Head office</span>'
                            : "";
                        return "<strong>" + CommonGrid.escapeHtml(params.value) + "</strong>" + headOffice;
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 1,
                    minWidth: 120
                },
                {
                    field: "contactPerson",
                    headerName: "Contact person",
                    flex: 1.4,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "city",
                    headerName: "City",
                    flex: 1.2,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "phone",
                    headerName: "Phone",
                    flex: 1.2,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.9,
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
