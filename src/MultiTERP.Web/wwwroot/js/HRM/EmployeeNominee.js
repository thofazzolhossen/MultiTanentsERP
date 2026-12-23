/* =========================================================
 * HRM Employee Nominee
 * Single-page CRUD with nominee photo upload, jQuery AJAX,
 * AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeNominee.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeNomineeGrid");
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
        const escapeHtml = App.escapeHtml;

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;
        let pendingDelete = null;
        let currentPhotoPath = null;
        let previewObjectUrl = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = ajax({ url: config.lookupsUrl, method: "GET" })
                    .then(function (data) {
                        lookups = data || {};
                        return lookups;
                    })
                    .fail(function () {
                        lookupsPromise = null;
                        toast("error", "Failed to load nominee form options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee nominees.");
                });
        }

        function fillEmployeeSelect() {
            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#nomineeEmployee"), employeeItems, "Select employee");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function safePhoto(path) {
            if (!path) {
                return null;
            }
            const value = String(path);
            return value.indexOf("/image/") === 0 ? value : null;
        }

        function revokePreview() {
            if (previewObjectUrl) {
                URL.revokeObjectURL(previewObjectUrl);
                previewObjectUrl = null;
            }
        }

        function setPreview(src, name) {
            const $target = $("#nomineePhotoPreview");
            if (src) {
                $target.addClass("has-image").html(
                    $("<img>").addClass("emp-avatar-image").attr("src", src).attr("alt", "")
                );
            } else {
                $target.removeClass("has-image").html(
                    $("<span>").addClass("emp-avatar-initials").text(App.initials(name || "Nominee"))
                );
            }
        }

        function resetForm() {
            const form = document.getElementById("nomineeForm");
            form.reset();
            $("#nomineeId").val("");
            setSelectValue("#nomineeEmployee", "");
            setSelectValue("#nomineeRelationship", "Spouse");
            setDateValue("#nomineeDob", "");
            setSelectValue("#nomineeGender", "");
            $("#nomineeIsPrimary").prop("checked", false);
            $("#nomineeRemovePhoto").prop("checked", false);
            $("#nomineeRemovePhotoWrap").prop("hidden", true);
            $("#nomineePhotoInput").val("");
            currentPhotoPath = null;
            revokePreview();
            setPreview(null, "Nominee");
            App.clearFormErrors("#nomineeForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillEmployeeSelect();
                $("#nomineeModalTitle").text("New employee nominee");
                $("#nomineeSaveText").text("Create nominee");
                App.openModal($("#nomineeModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillEmployeeSelect();
                $("#nomineeModalTitle").text("Edit employee nominee");
                $("#nomineeSaveText").text("Save changes");
                $("#nomineeId").val(data.id);
                setSelectValue("#nomineeEmployee", data.employeeId);
                $("#nomineeName").val(data.name || "");
                setSelectValue("#nomineeRelationship", data.relationship || "Spouse");
                setDateValue("#nomineeDob", App.isoDate(data.dateOfBirth));
                setSelectValue("#nomineeGender", data.gender || "");
                $("#nomineeNationalId").val(data.nationalId || "");
                $("#nomineePhone").val(data.phone || "");
                $("#nomineeEmail").val(data.email || "");
                $("#nomineeShare").val(data.sharePercentage === null || data.sharePercentage === undefined ? "" : data.sharePercentage);
                $("#nomineeIsPrimary").prop("checked", data.isPrimary === true);
                $("#nomineeAddress").val(data.address || "");
                $("#nomineeRemarks").val(data.remarks || "");

                currentPhotoPath = safePhoto(data.photoPath);
                $("#nomineeRemovePhotoWrap").prop("hidden", !currentPhotoPath);
                setPreview(currentPhotoPath, data.name);
                App.openModal($("#nomineeModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteNomineeName").text(data.name || "this nominee");
            App.openModal($("#deleteNomineeModal"));
        }

        $("#nomineeName").on("input", function () {
            if (!currentPhotoPath && !previewObjectUrl) {
                setPreview(null, this.value);
            }
        });

        $("#nomineePhotoInput").on("change", function () {
            const file = this.files && this.files[0];
            if (!file) {
                return;
            }

            revokePreview();
            previewObjectUrl = URL.createObjectURL(file);
            $("#nomineeRemovePhoto").prop("checked", false);
            setPreview(previewObjectUrl, $("#nomineeName").val() || "Nominee");
        });

        $("#nomineeRemovePhoto").on("change", function () {
            if (this.checked) {
                $("#nomineePhotoInput").val("");
                revokePreview();
                setPreview(null, $("#nomineeName").val() || "Nominee");
            } else {
                setPreview(currentPhotoPath, $("#nomineeName").val() || "Nominee");
            }
        });

        $("#nomineeForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#nomineeForm");

            const id = $("#nomineeId").val();
            const isEdit = Boolean(id);
            const formData = new FormData();
            formData.append("EmployeeId", $("#nomineeEmployee").val() || "");
            formData.append("Name", $("#nomineeName").val() || "");
            formData.append("Relationship", $("#nomineeRelationship").val() || "");
            if ($("#nomineeDob").val()) {
                formData.append("DateOfBirth", $("#nomineeDob").val());
            }
            formData.append("Gender", $("#nomineeGender").val() || "");
            formData.append("NationalId", $("#nomineeNationalId").val() || "");
            formData.append("Phone", $("#nomineePhone").val() || "");
            formData.append("Email", $("#nomineeEmail").val() || "");
            formData.append("Address", $("#nomineeAddress").val() || "");
            if ($("#nomineeShare").val() !== "") {
                formData.append("SharePercentage", $("#nomineeShare").val());
            }
            formData.append("IsPrimary", $("#nomineeIsPrimary").is(":checked") ? "true" : "false");
            formData.append("RemovePhoto", $("#nomineeRemovePhoto").is(":checked") ? "true" : "false");
            formData.append("Remarks", $("#nomineeRemarks").val() || "");
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const fileInput = document.getElementById("nomineePhotoInput");
            if (fileInput && fileInput.files && fileInput.files.length > 0) {
                formData.append("photo", fileInput.files[0]);
            }

            const $saveButton = $("#nomineeSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false
            })
                .done(function (response) {
                    App.closeModal($("#nomineeModal"));
                    toast("success", response.message || (isEdit ? "Nominee updated." : "Nominee created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#nomineeForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employee nominees.");
                    } else {
                        toast("error", "Unable to save the employee nominee.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteNominee").on("click", function () {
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
                    App.closeModal($("#deleteNomineeModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee nominee deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employee nominees.");
                    } else {
                        toast("error", "Unable to delete the employee nominee.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New nominee</span>",
                className: "cg-btn cg-btn-primary",
                title: "Add an employee nominee",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeNomineeGrid", {
            title: "Employee Nominees",
            exportFileName: "employee-nominees.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Nominee",
                    flex: 1.8,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const photo = safePhoto(params.data.photoPath);
                        const avatar = photo
                            ? '<img class="emp-grid-avatar" src="' + escapeHtml(photo) + '" alt="">'
                            : '<span class="emp-grid-avatar">' + escapeHtml(App.initials(params.data.name, "N")) + "</span>";
                        const primary = params.data.isPrimary
                            ? ' <span class="badge badge-tenant">Primary</span>'
                            : "";
                        return '<span class="emp-grid-person">' + avatar +
                            '<span><strong>' + escapeHtml(params.data.name) + "</strong>" + primary + "</span></span>";
                    }
                },
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.5,
                    minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + escapeHtml(params.data.employeeName) + "</strong>" +
                            '<div class="muted">' + escapeHtml(params.data.employeeNo || "") + "</div>";
                    }
                },
                {
                    field: "relationship",
                    headerName: "Relationship",
                    flex: 1,
                    minWidth: 120
                },
                {
                    field: "phone",
                    headerName: "Phone",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "sharePercentage",
                    headerName: "Share",
                    flex: 0.8,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const value = params.data.sharePercentage;
                        return value === null || value === undefined ? "-" : escapeHtml(value) + "%";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.1,
                    minWidth: 150,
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
