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


        function resetForm() {
            const form = document.getElementById("branchForm");
            form.reset();
            $("#branchId").val("");
            $("#branchIsHeadOffice").prop("checked", false);
            $("#branchIsActive").prop("checked", true);
            App.clearFormErrors("#branchForm");
        }

        function openCreateModal() {
            resetForm();
            $("#branchModalTitle").text("New branch");
            $("#branchSaveText").text("Create branch");
            App.openModal($("#branchModal"));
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
            App.openModal($("#branchModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteBranchName").text(data.name || "this branch");
            App.openModal($("#deleteBranchModal"));
        }

        $("#branchForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#branchForm");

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
                    App.closeModal($("#branchModal"));
                    toast("success", response.message || (isEdit ? "Branch updated." : "Branch created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#branchForm");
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
                    App.closeModal($("#deleteBranchModal"));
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
                        return "<strong>" + App.escapeHtml(params.value) + "</strong>" + headOffice;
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
                        return params.data ? App.statusBadge(params.value) : "";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.2,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return App.dateTime(params.value);
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.8,
                    minWidth: 120
                })
            ]
        });
    });
})(window.jQuery);
