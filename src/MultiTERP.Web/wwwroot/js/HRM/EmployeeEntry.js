/* =========================================================
 * HRM Employee Entry
 * Editable employee data-entry form with photo upload, repeatable
 * child records, file uploads and jQuery AJAX.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeEntry.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("EmployeeEntryPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token("#employeeEntryAntiForgery");
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const escapeHtml = App.escapeHtml;

        const $form = $("#employeeInformationForm");
        const $editor = $("#employeeEditorCard");

        let pendingDelete = null;
        let currentId = null;
        let currentFiles = [];
        let currentPhotoPath = null;
        let readOnly = false;

        const childCollections = {
            educations: { template: "#educationRowTemplate", prefix: "Educations", count: "#empEducationCount" },
            academicRecords: { template: "#academicRecordRowTemplate", prefix: "AcademicRecords", count: "#empAcademicCount" },
            employmentRecords: { template: "#employmentRecordRowTemplate", prefix: "EmploymentRecords", count: "#empHistoryCount" },
            parents: { template: "#parentRowTemplate", prefix: "Parents", count: "#empParentsCount" },
            jobResponsibilities: { template: "#jobResponsibilityRowTemplate", prefix: "JobResponsibilities", count: "#empResponsibilitiesCount" },
            salaryDetails: { template: "#salaryDetailRowTemplate", prefix: "SalaryDetails", count: "#empSalaryCount" },
            children: { template: "#childRowTemplate", prefix: "Children", count: "#empChildrenCount" },
            emergencyContacts: { template: "#emergencyContactRowTemplate", prefix: "EmergencyContacts", count: "#empEmergencyCount" }
        };

        function refreshFormSelects() {
            const $selects = $form.find("select");
            if (typeof window.initSelect2 === "function") {
                window.initSelect2($selects);
            }
            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($selects);
            }
        }

        function syncSelectDisabledState(disabled) {
            $form.find("select").each(function () {
                const $select = $(this);
                $select.prop("disabled", disabled);
                if ($select.hasClass("select2-hidden-accessible")) {
                    $select.trigger("change.select2");
                }
            });
        }

        function rowsFor(key) {
            return $form.find('[data-emp-rows="' + key + '"] [data-row]');
        }

        function renumberRows(key) {
            const definition = childCollections[key];
            if (!definition) {
                return;
            }

            rowsFor(key).each(function (index) {
                $(this).find("[data-name]").each(function () {
                    this.name = definition.prefix + "[" + index + "]." + this.dataset.name;
                });
            });
        }

        function updateCounts() {
            Object.keys(childCollections).forEach(function (key) {
                const definition = childCollections[key];
                const count = rowsFor(key).length;
                $(definition.count).text(count);
                $form.find('[data-emp-empty="' + key + '"]').prop("hidden", count > 0);
            });

            $("#empFilesCount").text(currentFiles.length);
        }

        function addChildRow(key, values) {
            const definition = childCollections[key];
            if (!definition) {
                return;
            }

            const template = document.querySelector(definition.template);
            if (!template) {
                return;
            }

            const $row = $(template.innerHTML);
            $row.find("[data-field]").each(function () {
                if (!values || !Object.prototype.hasOwnProperty.call(values, this.dataset.field)) {
                    return;
                }

                const value = values[this.dataset.field];
                if (this.type === "checkbox") {
                    this.checked = value === true;
                } else if (this.type === "date") {
                    this.value = App.isoDate(value);
                } else {
                    this.value = value === null || value === undefined ? "" : value;
                }
            });

            $row.find("[data-emp-remove]").prop("hidden", readOnly);
            $form.find('[data-emp-rows="' + key + '"]').append($row);
            renumberRows(key);
            updateCounts();

            if (typeof window.initSelect2 === "function") {
                window.initSelect2($row.find("select"));
            }
            if (typeof window.initDatePickers === "function") {
                window.initDatePickers($row[0]);
            }

            $row.find('input[type="date"]').trigger("input").trigger("change");
        }

        function renderChildRows(key, items) {
            $form.find('[data-emp-rows="' + key + '"]').empty();
            (items || []).forEach(function (item) {
                addChildRow(key, item);
            });
            renumberRows(key);
            updateCounts();
        }

        function clearChildRows() {
            Object.keys(childCollections).forEach(function (key) {
                $form.find('[data-emp-rows="' + key + '"]').empty();
                renumberRows(key);
            });
            updateCounts();
        }

        function populateMain(data) {
            $form.find("[data-emp-field]").each(function () {
                const field = this.dataset.empField;
                const value = data ? data[field] : null;

                if (this.type === "checkbox") {
                    this.checked = value === true;
                } else if (this.type === "date") {
                    this.value = App.isoDate(value);
                } else {
                    this.value = value === null || value === undefined ? "" : value;
                }
            });

            refreshFormSelects();
            $form.find('input[type="date"]').trigger("input").trigger("change");
        }

        function formatBytes(bytes) {
            const size = Number(bytes) || 0;
            if (size < 1024) {
                return size + " B";
            }
            if (size < 1024 * 1024) {
                return (size / 1024).toFixed(1) + " KB";
            }
            return (size / (1024 * 1024)).toFixed(1) + " MB";
        }

        function employeeName() {
            return [
                $form.find('[data-emp-field="firstName"]').val(),
                $form.find('[data-emp-field="lastName"]').val()
            ].filter(Boolean).join(" ").trim();
        }

        function renderAvatar(target, photoPath, name) {
            const $target = $(target);
            if (!$target.length) {
                return;
            }

            if (photoPath) {
                $target.addClass("has-image").html(
                    $("<img>").addClass("emp-avatar-image").attr("src", photoPath).attr("alt", "")
                );
            } else {
                $target.removeClass("has-image").html(
                    $("<span>").addClass("emp-avatar-initials").text(App.initials(name || "Employee"))
                );
            }
        }

        function setPhoto(photoPath) {
            currentPhotoPath = photoPath || null;
            const name = employeeName() || $("#employeeEditorTitle").text();
            renderAvatar("#employeeHeaderAvatar", currentPhotoPath, name);
            renderAvatar("#employeePhotoPreview", currentPhotoPath, name);
            $("#employeePhotoRemove").prop("hidden", !currentPhotoPath || readOnly || !canUpdate || !currentId);
            updatePhotoControls();
        }

        function updatePhotoControls() {
            const $hint = $("#employeePhotoHint");
            const $controls = $("#employeePhotoControls");
            const editable = !readOnly && canUpdate;

            $controls.prop("hidden", !editable);
            $("#employeePhotoUpload").prop("disabled", !editable || !currentId);

            if (readOnly) {
                $hint.prop("hidden", true);
            } else if (!currentId) {
                $hint.prop("hidden", false).text("Save the employee first, then upload a photo. PNG, JPG, GIF or WEBP up to 5 MB.");
            } else if (!canUpdate) {
                $hint.prop("hidden", false).text("You do not have permission to change employee photos.");
            } else {
                $hint.prop("hidden", true);
            }
        }

        function renderFiles(files) {
            currentFiles = files || [];
            const $list = $("#employeeFileList");
            $list.empty();

            $("#empFilesCount").text(currentFiles.length);
            $("#employeeFileEmpty").prop("hidden", currentFiles.length > 0);

            currentFiles.forEach(function (file) {
                const $item = $("<div>").addClass("emp-file-item");
                const details = [
                    file.documentType ? escapeHtml(file.documentType) : "",
                    escapeHtml(formatBytes(file.fileSize)),
                    "Uploaded " + escapeHtml(App.formatDate(App.isoDate(file.uploadedOn)))
                ].filter(Boolean).join(" \u2022 ");

                $item.append(
                    $("<div>").addClass("emp-file-meta").append(
                        $("<strong>").text(file.title || file.fileName),
                        $("<span>").addClass("muted").text(file.fileName),
                        $("<span>").addClass("muted").html(details)
                    )
                );

                const $actions = $("<div>").addClass("emp-file-actions");
                const downloadUrl = makeUrl(config.downloadUrl, file.id);
                $actions.append(
                    $("<a>")
                        .addClass("btn btn-outline btn-sm")
                        .attr("href", downloadUrl)
                        .attr("target", "_blank")
                        .attr("rel", "noopener")
                        .text("Download")
                );

                if (canDelete && !readOnly) {
                    $actions.append(
                        $("<button>")
                            .attr("type", "button")
                            .addClass("btn btn-sm btn-danger")
                            .attr("data-delete-file", file.id)
                            .text("Delete")
                    );
                }

                $item.append($actions);
                $list.append($item);
            });
        }

        function updateFileControls() {
            const uploadAllowed = !readOnly && Boolean(currentId) && canUpdate;
            $("#employeeFileUploadControls").prop("hidden", !uploadAllowed);

            const $hint = $("#employeeFilesHint");
            if (readOnly) {
                $hint.prop("hidden", true);
            } else if (!currentId) {
                $hint.prop("hidden", false).text("Save the employee first, then upload files.");
            } else if (!canUpdate) {
                $hint.prop("hidden", false).text("You do not have permission to upload employee files.");
            } else {
                $hint.prop("hidden", true);
            }
        }

        function updateDeleteButton() {
            $("#employeeDelete").prop("hidden", readOnly || !canDelete || !currentId);
        }

        function setReadOnly(value) {
            readOnly = value;
            $form.find("input, select, textarea").prop("disabled", value);
            syncSelectDisabledState(value);
            $form.find(".emp-add-btn").prop("hidden", value);
            $form.find("[data-emp-remove]").prop("hidden", value);
            $("#employeeSave, #employeeSaveBottom").prop("hidden", value);
            $("#employeeCancelEditor").prop("hidden", value);
            updateDeleteButton();
            updatePhotoControls();
            updateFileControls();
            renderFiles(currentFiles);
            setPhoto(currentPhotoPath);
        }

        function clearValidation() {
            App.clearFormErrors("#employeeInformationForm", "#employeeInformationFormError");
        }

        function resetEditor() {
            const formElement = $form[0];
            formElement.reset();
            $("#employeeId").val("");
            currentId = null;
            currentFiles = [];
            currentPhotoPath = null;
            clearValidation();
            clearChildRows();
            renderFiles([]);
            $("#employeePhotoError").prop("hidden", true).text("");
            $("#employeePhotoInput").val("");
            renderAvatar("#employeeHeaderAvatar", null, "Employee");
            renderAvatar("#employeePhotoPreview", null, "Employee");
            refreshFormSelects();
            $form.find('input[type="date"]').trigger("input").trigger("change");
            setReadOnly(false);
            updatePhotoControls();
            updateDeleteButton();
        }

        function goToEmployeeInformation() {
            if (config.infoUrl) {
                window.location.href = config.infoUrl;
            }
        }

        function switchTab(key) {
            $editor.find(".emp-tab-card[data-emp-tab]").each(function () {
                const active = this.dataset.empTab === key;
                $(this).toggleClass("is-active", active).attr("aria-selected", active ? "true" : "false");
            });

            $editor.find("[data-emp-panel]").each(function () {
                $(this).prop("hidden", this.dataset.empPanel !== key);
            });

            const $select = $("#employeeTabSelect");
            if ($select.length) {
                $select.val(key);
                if (typeof window.refreshSelect2 === "function") {
                    window.refreshSelect2($select);
                }
            }

            const $active = $editor.find('.emp-tab-card[data-emp-tab="' + key + '"]');
            const title = $active.find("strong").text() || $active.text().trim();
            if (title) {
                $("#employeeActiveTabTitle").text(title);
            }
        }

        function setEditorHeading(title, subtitle) {
            $("#employeeEditorTitle").text(title);
            $("#employeeEditorSubtitle").text(subtitle);
        }

        function updateSaveLabels(text) {
            $("#employeeSaveText, #employeeSaveBottomText").text(text);
        }

        function capitalize(value) {
            return value ? value.charAt(0).toUpperCase() + value.slice(1) : value;
        }

        function buildPayload() {
            const payload = [];

            function appendField(name, element) {
                if (!name) {
                    return;
                }

                if (element.type === "checkbox") {
                    payload.push({ name: name, value: element.checked ? "true" : "false" });
                } else {
                    payload.push({ name: name, value: element.value });
                }
            }

            $form.find("[data-emp-field]").each(function () {
                appendField(capitalize(this.dataset.empField), this);
            });

            $form.find('[data-emp-rows] [data-row]').find("[data-name]").each(function () {
                appendField(this.name, this);
            });

            payload.push({ name: "__RequestVerificationToken", value: antiForgeryToken });
            return payload;
        }

        function openCreateEditor() {
            if (!canCreate) {
                return;
            }

            resetEditor();
            setEditorHeading(
                "New employee",
                "Complete the sections below. Each information group is stored in its own employee table."
            );
            updateSaveLabels("Create employee");
            $form.find("input, select, textarea").prop("disabled", false);
            syncSelectDisabledState(false);
            $("#employeeSave").prop("hidden", false);
            $("#employeeCancelEditor").prop("hidden", false);

            const $joinedOn = $form.find('[data-emp-field="joinedOn"]');
            $joinedOn.val(App.localTodayIso()).trigger("input").trigger("change");

            updateDeleteButton();
            updatePhotoControls();
            updateFileControls();
            switchTab("personal");
            $form.find('[data-emp-field="employeeNo"]').trigger("focus");
        }

        function startNewEntry() {
            if (canCreate) {
                openCreateEditor();
                return;
            }

            resetEditor();
            setEditorHeading(
                "New employee",
                "You have read-only access to employee entry. Contact an administrator to create or edit employee records."
            );
            updateSaveLabels("Create employee");
            setReadOnly(true);
            switchTab("personal");
        }

        function applyDetail(data, viewOnly) {
            resetEditor();
            currentId = data.id;
            $("#employeeId").val(data.id);
            populateMain(data);

            Object.keys(childCollections).forEach(function (key) {
                renderChildRows(key, data[key] || []);
            });

            renderFiles(data.files || []);

            const name = [data.firstName, data.middleName, data.lastName].filter(Boolean).join(" ") || data.employeeNo;
            const editable = canUpdate && !viewOnly;
            setEditorHeading(
                viewOnly ? "View employee" : "Edit employee",
                (data.employeeNo ? data.employeeNo + " \u2022 " : "") + name
            );
            updateSaveLabels("Save changes");
            setReadOnly(!editable);
            $("#employeeSave, #employeeSaveBottom").prop("hidden", !editable);
            setPhoto(data.photoPath || null);
            updateFileControls();
            updateDeleteButton();
            switchTab("personal");
        }

        function openEditor(id, viewOnly) {
            ajax({ url: makeUrl(config.getUrl, id), method: "GET" })
                .done(function (response) {
                    if (!response || !response.data) {
                        toast("error", "Unable to load the employee.");
                        return;
                    }

                    applyDetail(response.data, Boolean(viewOnly));
                })
                .fail(function (xhr) {
                    if (xhr.status === 404) {
                        toast("error", "That employee no longer exists.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view employees.");
                    } else {
                        toast("error", "Unable to load the employee.");
                    }
                });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteEmployeeName").text(data.fullName || data.employeeNo || "this employee");
            $("#deleteEmployeeError").prop("hidden", true).text("");
            App.openModal($("#deleteEmployeeModal"));
        }

        $form.on("submit", function (event) {
            event.preventDefault();
            if (readOnly) {
                return;
            }

            clearValidation();

            const isEdit = Boolean(currentId);
            const payload = buildPayload();

            const $buttons = $("#employeeSave, #employeeSaveBottom").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, currentId) : config.createUrl,
                method: "POST",
                data: $.param(payload)
            })
                .done(function (response) {
                    const employee = response.data || {};
                    if (!isEdit && employee.id) {
                        currentId = employee.id;
                        $("#employeeId").val(employee.id);
                    }

                    const fullName = employee.fullName || employeeName();
                    if (currentId) {
                        setEditorHeading(
                            canUpdate ? "Edit employee" : "View employee",
                            (employee.employeeNo || $form.find('[data-emp-field="employeeNo"]').val() || "") +
                            (fullName ? " \u2022 " + fullName : "")
                        );
                    }

                    if (!canUpdate) {
                        setReadOnly(true);
                    } else {
                        updateSaveLabels("Save changes");
                        updateFileControls();
                        updatePhotoControls();
                        setPhoto(currentPhotoPath);
                        updateDeleteButton();
                    }

                    toast("success", response.message || (isEdit ? "Employee updated." : "Employee created."));
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#employeeInformationForm", "#employeeInformationFormError");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employees.");
                    } else {
                        toast("error", "Unable to save the employee.");
                    }
                })
                .always(function () {
                    $buttons.prop("disabled", false);
                });
        });

        $("#employeePhotoUpload").on("click", function () {
            if (!currentId || !canUpdate || readOnly) {
                return;
            }

            const input = document.getElementById("employeePhotoInput");
            const $error = $("#employeePhotoError").prop("hidden", true).text("");
            if (!input || !input.files || input.files.length === 0) {
                $error.text("Choose an image to upload.").prop("hidden", false);
                return;
            }

            const formData = new FormData();
            formData.append("employeeId", currentId);
            formData.append("photo", input.files[0]);
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $(this).prop("disabled", true);
            ajax({
                url: config.uploadPhotoUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false
            })
                .done(function (response) {
                    const photoPath = response && response.data ? response.data.photoPath : null;
                    input.value = "";
                    setPhoto(photoPath);
                    toast("success", (response && response.message) || "Employee photo updated.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $error.text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to change employee photos.");
                    } else {
                        toast("error", "Unable to upload the employee photo.");
                    }
                })
                .always(function () {
                    updatePhotoControls();
                });
        });

        $("#employeePhotoRemove").on("click", function () {
            if (!currentId || !canUpdate || readOnly || !currentPhotoPath) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#employeePhotoError").prop("hidden", true).text("");
            ajax({
                url: config.deletePhotoUrl,
                method: "POST",
                data: {
                    employeeId: currentId,
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    setPhoto(null);
                    toast("success", (response && response.message) || "Employee photo removed.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#employeePhotoError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to change employee photos.");
                    } else {
                        toast("error", "Unable to remove the employee photo.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#employeeCancelEditor").on("click", function () {
            if (currentId) {
                goToEmployeeInformation();
            } else {
                startNewEntry();
            }
        });

        $("#employeeDelete").on("click", function () {
            if (!currentId || !canDelete || readOnly) {
                return;
            }

            openDeleteModal({
                id: currentId,
                fullName: employeeName() || "this employee",
                employeeNo: $form.find('[data-emp-field="employeeNo"]').val() || ""
            });
        });

        $editor.on("click", ".emp-tab-card[data-emp-tab]", function () {
            switchTab(this.dataset.empTab);
        });

        $("#employeeTabSelect").on("change", function () {
            switchTab(this.value);
        });

        $form.on("click", "[data-emp-add]", function () {
            if (readOnly) {
                return;
            }

            addChildRow($(this).attr("data-emp-add"));
        });

        $form.on("click", "[data-emp-remove]", function () {
            if (readOnly) {
                return;
            }

            const $row = $(this).closest("[data-row]");
            const key = $row.closest("[data-emp-rows]").attr("data-emp-rows");
            $row.remove();
            renumberRows(key);
            updateCounts();
        });

        $("#employeeFileUpload").on("click", function () {
            if (!currentId || !canUpdate || readOnly) {
                return;
            }

            const input = document.getElementById("employeeFileInput");
            const $error = $("#employeeFileError").prop("hidden", true).text("");
            if (!input || !input.files || input.files.length === 0) {
                $error.text("Choose a file to upload.").prop("hidden", false);
                return;
            }

            const formData = new FormData();
            formData.append("employeeId", currentId);
            formData.append("title", $("#employeeFileTitle").val() || "");
            formData.append("documentType", $("#employeeFileDocumentType").val() || "");
            formData.append("remarks", $("#employeeFileRemarks").val() || "");
            formData.append("file", input.files[0]);
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $(this).prop("disabled", true);
            ajax({
                url: config.uploadUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false
            })
                .done(function (response) {
                    if (response && response.data) {
                        renderFiles([response.data].concat(currentFiles));
                    }
                    input.value = "";
                    $("#employeeFileTitle, #employeeFileRemarks").val("");
                    toast("success", (response && response.message) || "File uploaded.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $error.text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to upload files.");
                    } else {
                        toast("error", "Unable to upload the file.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#employeeFileList").on("click", "[data-delete-file]", function () {
            if (!canDelete || readOnly) {
                return;
            }

            const fileId = $(this).attr("data-delete-file");
            const $button = $(this).prop("disabled", true);

            ajax({
                url: makeUrl(config.deleteFileUrl, fileId),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    renderFiles(currentFiles.filter(function (file) {
                        return file.id !== fileId;
                    }));
                    toast("success", (response && response.message) || "File deleted.");
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete files.");
                    } else {
                        toast("error", "Unable to delete the file.");
                    }
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteEmployee").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteEmployeeError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    const deletedId = pendingDelete.id;
                    App.closeModal($("#deleteEmployeeModal"));
                    pendingDelete = null;
                    toast("success", (response && response.message) || "Employee deleted.");
                    if (currentId === deletedId) {
                        startNewEntry();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteEmployeeError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employees.");
                    } else {
                        toast("error", "Unable to delete the employee.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const params = new URLSearchParams(window.location.search);
        const initialId = params.get("id");
        startNewEntry();
        if (initialId) {
            openEditor(initialId, false);
        }
    });
})(window.jQuery);
