/* =========================================================
 * HRM Leave Application
 * Apply for leave with half-day/full-day, reason and document.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveApplication.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveApplicationGrid");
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
        let lookups = null;
        let lookupsPromise = null;
        let pendingAction = null;
        let editingDocumentName = null;
        let editingDocumentUrl = null;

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
                            toast("error", "Failed to load leave options.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
        }

        function policyItems() {
            return ((lookups && lookups.leavePolicies) || []).map(function (p) {
                return { id: p.id, name: p.name + (p.code ? " (" + p.code + ")" : "") };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveApplicationEmployee"), employeeItems(), "All employees");
            App.fillSelect($("#leaveApplicationType"), typeItems(), "All leave types");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveApplicationFormEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#leaveApplicationFormType"), typeItems(), "Select leave type");
            App.fillSelect($("#leaveApplicationFormPolicy"), policyItems(), "Use policy by date");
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

        function filterParams() {
            const params = {};
            const status = $("#leaveApplicationStatus").val();
            const employeeId = $("#leaveApplicationEmployee").val();
            const leaveTypeId = $("#leaveApplicationType").val();
            const fromDate = $("#leaveApplicationFromDate").val();
            const toDate = $("#leaveApplicationToDate").val();
            if (status) {
                params.status = status;
            }
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (leaveTypeId) {
                params.leaveTypeId = leaveTypeId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load leave applications.");
                });
        }

        const statusTones = {
            Pending: "warning",
            Approved: "success",
            Rejected: "danger",
            Cancelled: "muted"
        };

        function sessionLabel(value) {
            if (value === "FirstHalf") {
                return "First half";
            }
            if (value === "SecondHalf") {
                return "Second half";
            }
            return "";
        }

        function toggleHalfDayField() {
            const isHalfDay = $("#leaveApplicationHalfDay").prop("checked");
            $("#leaveApplicationHalfDaySessionField").prop("hidden", !isHalfDay);
        }

        function updateDocumentHint(name, url) {
            const $hint = $("#leaveApplicationDocumentHint");
            if (name) {
                const link = url
                    ? ' <a href="' + App.escapeHtml(url) + '" target="_blank" rel="noopener">View current</a>'
                    : "";
                $hint.html("Current file: " + App.escapeHtml(name) + "." + link +
                    " Choose a file to replace it (PDF, Office, text, CSV or image up to 10 MB).");
            } else {
                $hint.text("PDF, Office, text, CSV or image up to 10 MB.");
            }
        }

        function resetForm() {
            document.getElementById("leaveApplicationForm").reset();
            $("#leaveApplicationId").val("");
            setSelectValue("#leaveApplicationFormEmployee", "");
            setSelectValue("#leaveApplicationFormType", "");
            setSelectValue("#leaveApplicationFormPolicy", "");
            $("#leaveApplicationHalfDay").prop("checked", false);
            setDateValue("#leaveApplicationFormFromDate", App.localTodayIso());
            setDateValue("#leaveApplicationFormToDate", App.localTodayIso());
            $("#leaveApplicationHalfDaySession").val("FirstHalf");
            $("#leaveApplicationReason").val("");
            editingDocumentName = null;
            editingDocumentUrl = null;
            toggleHalfDayField();
            updateDocumentHint(null, null);
            App.clearFormErrors("#leaveApplicationForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveApplicationModalTitle").text("New leave application");
                App.openModal($("#leaveApplicationModal"));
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
                resetForm();
                fillModalSelects();
                $("#leaveApplicationId").val(data.id);
                setSelectValue("#leaveApplicationFormEmployee", data.employeeId);
                setSelectValue("#leaveApplicationFormType", data.leaveTypeId);
                setSelectValue("#leaveApplicationFormPolicy", data.leavePolicyId || "");
                $("#leaveApplicationHalfDay").prop("checked", data.isHalfDay === true);
                setDateValue("#leaveApplicationFormFromDate", App.isoDate(data.fromDate));
                setDateValue("#leaveApplicationFormToDate", App.isoDate(data.toDate));
                $("#leaveApplicationHalfDaySession").val(data.halfDaySession || "FirstHalf");
                $("#leaveApplicationReason").val(data.reason || "");
                editingDocumentName = data.supportingDocumentName || null;
                editingDocumentUrl = data.supportingDocumentName
                    ? makeUrl(config.downloadUrl, data.id)
                    : null;
                toggleHalfDayField();
                updateDocumentHint(editingDocumentName, editingDocumentUrl);
                $("#leaveApplicationModalTitle").text("Edit leave application");
                App.openModal($("#leaveApplicationModal"));
            });
        }

        function openActionModal(data, action) {
            if (!data) {
                return;
            }
            pendingAction = { row: data, action: action };
            const isCancel = action === "cancel";
            const name = (data.employeeName || "this employee") + " (" +
                App.formatDate(data.fromDate) + " to " + App.formatDate(data.toDate) + ")";
            if (isCancel) {
                $("#cancelLeaveApplicationName").text(name);
                $("#cancelLeaveApplicationError").prop("hidden", true).text("");
                App.openModal($("#cancelLeaveApplicationModal"));
            } else {
                $("#deleteLeaveApplicationName").text(name);
                $("#deleteLeaveApplicationError").prop("hidden", true).text("");
                App.openModal($("#deleteLeaveApplicationModal"));
            }
        }

        function performAction() {
            if (!pendingAction) {
                return;
            }
            const target = pendingAction;
            const isCancel = target.action === "cancel";
            const urlTemplate = isCancel ? config.cancelUrl : config.deleteUrl;
            const $button = $(isCancel ? "#confirmCancelLeaveApplication" : "#confirmDeleteLeaveApplication")
                .prop("disabled", true);
            const $error = $(isCancel ? "#cancelLeaveApplicationError" : "#deleteLeaveApplicationError")
                .prop("hidden", true).text("");

            ajax({
                url: makeUrl(urlTemplate, target.row.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($(isCancel ? "#cancelLeaveApplicationModal" : "#deleteLeaveApplicationModal"));
                    pendingAction = null;
                    toast("success", response.message || (isCancel ? "Leave application cancelled." : "Leave application deleted."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $error.text(xhr.responseJSON.message).prop("hidden", false);
                    } else {
                        toast("error", "Unable to process the leave application.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        }

        $("#leaveApplicationFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApplicationReset").on("click", function () {
            setSelectValue("#leaveApplicationStatus", "");
            setSelectValue("#leaveApplicationEmployee", "");
            setSelectValue("#leaveApplicationType", "");
            setDateValue("#leaveApplicationFromDate", "");
            setDateValue("#leaveApplicationToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApplicationHalfDay").on("change", toggleHalfDayField);

        $("#leaveApplicationForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#leaveApplicationForm");

            const id = $("#leaveApplicationId").val();
            const isEdit = Boolean(id);
            const fileInput = document.getElementById("leaveApplicationDocument");
            const file = fileInput && fileInput.files && fileInput.files.length
                ? fileInput.files[0]
                : null;

            if (file && file.size > 10 * 1024 * 1024) {
                App.showFormErrors({
                    message: "The supporting document must be 10 MB or smaller.",
                    errors: { SupportingDocument: ["The supporting document must be 10 MB or smaller."] }
                }, "#leaveApplicationForm");
                return;
            }

            const formData = new FormData();
            formData.append("EmployeeId", $("#leaveApplicationFormEmployee").val() || "");
            formData.append("LeaveTypeId", $("#leaveApplicationFormType").val() || "");
            const policyId = $("#leaveApplicationFormPolicy").val();
            if (policyId) {
                formData.append("LeavePolicyId", policyId);
            }
            formData.append("FromDate", $("#leaveApplicationFormFromDate").val() || "");
            formData.append("ToDate", $("#leaveApplicationFormToDate").val() || "");
            formData.append("IsHalfDay", $("#leaveApplicationHalfDay").prop("checked") ? "true" : "false");
            if ($("#leaveApplicationHalfDay").prop("checked")) {
                formData.append("HalfDaySession", $("#leaveApplicationHalfDaySession").val() || "FirstHalf");
            }
            formData.append("Reason", $("#leaveApplicationReason").val() || "");
            if (file) {
                formData.append("SupportingDocument", file);
            }
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $("#leaveApplicationSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false
            })
                .done(function (response) {
                    App.closeModal($("#leaveApplicationModal"));
                    toast("success", response.message || (isEdit ? "Leave application updated." : "Leave application submitted."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#leaveApplicationForm");
                    } else {
                        toast("error", "Unable to submit the leave application.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmCancelLeaveApplication").on("click", performAction);
        $("#confirmDeleteLeaveApplication").on("click", performAction);

        grid = window.initGrid("LeaveApplicationGrid", {
            title: "Leave Applications",
            exportFileName: "leave-applications.csv",
            rowData: loadData,
            buttons: canCreate ? [{
                html: icons.add + "<span>New leave application</span>",
                className: "cg-btn cg-btn-primary",
                onClick: function () { openCreateModal(); }
            }] : [],
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.4,
                    minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const meta = [params.data.employeeNo, params.data.departmentName, params.data.branchName]
                            .filter(function (x) { return Boolean(x); })
                            .join(" - ");
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (meta ? '<div class="muted">' + App.escapeHtml(meta) + "</div>" : "");
                    }
                },
                { field: "leaveTypeName", headerName: "Leave type", flex: 0.85, minWidth: 115 },
                {
                    field: "fromDate",
                    headerName: "From",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "toDate",
                    headerName: "To",
                    flex: 0.7,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "totalDays",
                    headerName: "Days",
                    flex: 0.55,
                    minWidth: 85,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const days = App.formatQty(params.data.totalDays) + " day(s)";
                        const session = params.data.isHalfDay
                            ? " (" + sessionLabel(params.data.halfDaySession || "FirstHalf") + ")"
                            : "";
                        return App.escapeHtml(days + session);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.25,
                    minWidth: 140,
                    valueFormatter: function (params) { return params.value || "-"; }
                },
                {
                    field: "supportingDocumentName",
                    headerName: "Document",
                    flex: 0.75,
                    minWidth: 105,
                    sortable: false,
                    cellRenderer: function (params) {
                        if (!params.data || !params.data.supportingDocumentName) {
                            return '<span class="muted">-</span>';
                        }
                        const url = makeUrl(config.downloadUrl, params.data.id);
                        return '<a href="' + App.escapeHtml(url) + '" target="_blank" rel="noopener">' +
                            '<i class="fa-solid fa-paperclip" aria-hidden="true"></i> ' +
                            App.escapeHtml(params.data.supportingDocumentName) + "</a>";
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const badge = App.toneBadge(params.data.status || "-", statusTones[params.data.status] || "muted");
                        const meta = [];
                        meta.push("Level " + (Number(params.data.currentApprovalLevel) || 0) +
                            "/" + (Number(params.data.requiredApprovalLevels) || 1));
                        const sub = '<div class="muted">' + App.escapeHtml(meta.join(" - ")) + "</div>";
                        const remarks = params.data.approverRemarks
                            ? '<div class="muted">' + App.escapeHtml(params.data.approverRemarks) + "</div>"
                            : "";
                        return badge + sub + remarks;
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.85,
                    minWidth: 125,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const data = params.data;
                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (data.supportingDocumentName) {
                            const documentLink = document.createElement("a");
                            documentLink.className = "icon-btn icon-btn-view";
                            documentLink.href = makeUrl(config.downloadUrl, data.id);
                            documentLink.target = "_blank";
                            documentLink.rel = "noopener";
                            documentLink.title = "Download supporting document";
                            documentLink.setAttribute("aria-label", documentLink.title);
                            documentLink.innerHTML = '<i class="fa-solid fa-paperclip" aria-hidden="true"></i>';
                            wrap.appendChild(documentLink);
                        }

                        const isPending = data.status === "Pending";
                        const canEditRow = canUpdate && isPending && (Number(data.currentApprovalLevel) || 0) === 0;
                        if (canEditRow) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit leave application";
                            editButton.setAttribute("aria-label", editButton.title);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () { openEditModal(data); });
                            wrap.appendChild(editButton);
                        }

                        if (canUpdate && (isPending || data.status === "Approved")) {
                            const cancelButton = document.createElement("button");
                            cancelButton.type = "button";
                            cancelButton.className = "icon-btn icon-btn-edit";
                            cancelButton.title = "Cancel leave application";
                            cancelButton.setAttribute("aria-label", cancelButton.title);
                            cancelButton.innerHTML = '<i class="fa-solid fa-ban" aria-hidden="true"></i>';
                            cancelButton.addEventListener("click", function () { openActionModal(data, "cancel"); });
                            wrap.appendChild(cancelButton);
                        }

                        if (canDelete && isPending) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete leave application";
                            deleteButton.setAttribute("aria-label", deleteButton.title);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () { openActionModal(data, "delete"); });
                            wrap.appendChild(deleteButton);
                        }

                        return wrap.children.length ? wrap : '<span class="muted">-</span>';
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
