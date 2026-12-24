/* =========================================================
 * HRM Leave Supporting Document
 * Upload, replace, download and delete leave documents.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveSupportingDocument.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveSupportingDocumentGrid");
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
        const formSelector = "#leaveSupportingDocumentForm";
        const defaultFileHint = "PDF, Office, text, CSV or image up to 10 MB.";

        let grid = null;
        let pendingDelete = null;
        let lookups = null;
        let lookupsPromise = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }
            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load leave applications.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function applicationItems() {
            return ((lookups && lookups.applications) || []).map(function (a) {
                return { id: a.id, name: a.name };
            });
        }

        function fillFilterSelect() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveSupportingDocumentFilterApplication"), applicationItems(), "All leave applications");
        }

        function fillModalSelect() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveSupportingDocumentApplication"), applicationItems(), "Not linked to an application");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function filterParams() {
            const params = {};
            const applicationId = $("#leaveSupportingDocumentFilterApplication").val();
            if (applicationId) {
                params.leaveApplicationId = applicationId;
            }
            return params;
        }

        function resetForm() {
            document.getElementById("leaveSupportingDocumentForm").reset();
            $("#leaveSupportingDocumentId").val("");
            setSelectValue("#leaveSupportingDocumentApplication", "");
            $("#leaveSupportingDocumentFile").val("");
            $("#leaveSupportingDocumentFileHint").text(defaultFileHint);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                fillModalSelect();
                resetForm();
                $("#leaveSupportingDocumentModalTitle").text("Upload supporting document");
                $("#leaveSupportingDocumentSave").text("Upload document");
                App.openModal($("#leaveSupportingDocumentModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                fillModalSelect();
                resetForm();
                $("#leaveSupportingDocumentModalTitle").text("Edit supporting document");
                $("#leaveSupportingDocumentSave").text("Save changes");
                $("#leaveSupportingDocumentId").val(data.id);
                setSelectValue("#leaveSupportingDocumentApplication", data.leaveApplicationId || "");
                $("#leaveSupportingDocumentNotes").val(data.notes || "");
                $("#leaveSupportingDocumentFileHint").text(
                    "Current file: " + (data.documentName || "document") +
                    ". Choose a new file only if you want to replace it.");
                App.openModal($("#leaveSupportingDocumentModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveSupportingDocumentName").text(data.documentName || "this document");
            $("#deleteLeaveSupportingDocumentError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveSupportingDocumentModal"));
        }

        $("#leaveSupportingDocumentFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveSupportingDocumentReset").on("click", function () {
            setSelectValue("#leaveSupportingDocumentFilterApplication", "");
            if (grid) {
                grid.refresh();
            }
        });

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveSupportingDocumentId").val();
            const isEdit = Boolean(id);
            const fileInput = document.getElementById("leaveSupportingDocumentFile");
            const file = fileInput && fileInput.files && fileInput.files.length ? fileInput.files[0] : null;

            if (!isEdit && !file) {
                $("#leaveSupportingDocumentFormError")
                    .text("Choose a supporting document file to upload.")
                    .prop("hidden", false);
                return;
            }

            const data = new FormData();
            const applicationId = $("#leaveSupportingDocumentApplication").val();
            if (applicationId) {
                data.append("LeaveApplicationId", applicationId);
            }
            data.append("Notes", $("#leaveSupportingDocumentNotes").val() || "");
            if (file) {
                data.append("documentFile", file);
            }
            data.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $("#leaveSupportingDocumentSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: data,
                processData: false,
                contentType: false
            })
                .done(function (response) {
                    App.closeModal($("#leaveSupportingDocumentModal"));
                    toast("success", response.message || (isEdit ? "Supporting document updated." : "Supporting document uploaded."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save supporting documents.");
                    } else {
                        toast("error", "Unable to save the supporting document.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveSupportingDocument").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveSupportingDocumentError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveSupportingDocumentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Supporting document deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveSupportingDocumentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete supporting documents.");
                    } else {
                        toast("error", "Unable to delete the supporting document.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>Upload document</span>",
                className: "cg-btn cg-btn-primary",
                title: "Upload a supporting document",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveSupportingDocumentGrid", {
            title: "Supporting Documents",
            exportFileName: "leave-supporting-documents.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                    .fail(function () {
                        toast("error", "Failed to load supporting documents.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "documentName",
                    headerName: "Document",
                    flex: 1.5,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const href = makeUrl(config.downloadUrl, params.data.id);
                        return '<a href="' + App.escapeHtml(href) + '" target="_blank" rel="noopener">' +
                            "<strong>" + App.escapeHtml(params.data.documentName) + "</strong></a>" +
                            '<div class="muted">' + App.formatBytes(params.data.fileSizeBytes) + "</div>";
                    }
                },
                {
                    field: "employeeName",
                    headerName: "Employee / application",
                    flex: 1.3,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        if (!params.data || !params.data.employeeName) {
                            return "Not linked";
                        }
                        return params.data.employeeNo
                            ? params.data.employeeNo + " - " + params.data.employeeName
                            : params.data.employeeName;
                    }
                },
                {
                    field: "leaveTypeName",
                    headerName: "Leave type",
                    flex: 0.9,
                    minWidth: 115,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "notes",
                    headerName: "Notes",
                    flex: 1.3,
                    minWidth: 140,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "creationTime",
                    headerName: "Uploaded",
                    flex: 0.8,
                    minWidth: 115,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.documentName || "document"; }
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelect();
        });
    });
})(window.jQuery);
