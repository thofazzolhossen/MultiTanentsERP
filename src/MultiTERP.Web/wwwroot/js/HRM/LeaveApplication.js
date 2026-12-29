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
        const $filterForm = $("#leaveApplicationFilterForm");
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
        let balancePreview = null;
        let balancePreviewRequestId = 0;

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

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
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

        function parseDateOnly(value) {
            const text = String(value || "").slice(0, 10);
            const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text);
            if (!match) {
                return null;
            }
            const date = new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3]));
            return isNaN(date.getTime()) ? null : date;
        }

        function requestedDays() {
            const from = parseDateOnly($("#leaveApplicationFormFromDate").val());
            const to = parseDateOnly($("#leaveApplicationFormToDate").val());
            if (!from || !to || to < from) {
                return null;
            }
            if ($("#leaveApplicationHalfDay").prop("checked")) {
                return 0.5;
            }
            return Math.round((to - from) / 86400000) + 1;
        }

        function formatPreviewDays(value) {
            const number = Number(value) || 0;
            return App.formatQty ? String(App.formatQty(number)) : String(number);
        }

        function resetBalancePreview() {
            balancePreviewRequestId++;
            balancePreview = null;
            $("#leaveApplicationBalancePreview")
                .prop("hidden", true)
                .removeClass("is-loading is-insufficient");
            $("#leaveApplicationBalanceWarning").prop("hidden", true).text("");
            $("#leaveApplicationBalanceAvailableItem").removeClass("is-negative");
        }

        function renderBalancePreview(data) {
            balancePreview = data || null;
            const $panel = $("#leaveApplicationBalancePreview");
            if (!data) {
                $panel.prop("hidden", true);
                return;
            }

            const year = Number(data.leaveYear) || 0;
            const remaining = Number(data.remainingDays) || 0;
            const requested = requestedDays();
            const insufficient = requested !== null && requested > remaining;
            const closed = data.isLeaveYearClosed === true;

            $("#leaveApplicationBalanceYear").text(year ? "Leave year " + year : "");
            $("#leaveApplicationBalanceEntitlement").text(formatPreviewDays(data.entitlementDays));
            $("#leaveApplicationBalanceOpening").text(formatPreviewDays(data.openingDays));
            $("#leaveApplicationBalanceAdjustment").text(formatPreviewDays(data.adjustmentDays));
            $("#leaveApplicationBalanceAvailed").text(formatPreviewDays(data.availedDays));
            $("#leaveApplicationBalanceRemaining").text(formatPreviewDays(remaining));
            $("#leaveApplicationBalanceAvailableItem").toggleClass("is-negative", remaining < 0);

            const noteParts = [];
            if (data.leavePolicyName) {
                noteParts.push("Policy: " + data.leavePolicyName + ".");
            } else {
                noteParts.push("No applicable active leave policy entitlement was found for leave year " + year + ".");
            }
            noteParts.push("Available = entitlement + opening balance for " + year +
                " + adjustments - approved leave availed in " + year + ".");
            if (requested !== null) {
                noteParts.push("This request: " + formatPreviewDays(requested) + " day(s).");
            }
            $("#leaveApplicationBalanceNote").text(noteParts.join(" "));

            const warnings = [];
            if (closed) {
                warnings.push("Leave year " + year + " is marked closed in Leave Year Selection.");
            }
            if (remaining < 0) {
                warnings.push("Available balance is negative (" + formatPreviewDays(remaining) + " day(s)).");
            } else if (insufficient) {
                warnings.push("Requested " + formatPreviewDays(requested) +
                    " day(s) exceeds the available balance of " + formatPreviewDays(remaining) + " day(s).");
            }
            const $warning = $("#leaveApplicationBalanceWarning");
            if (warnings.length) {
                $warning.text(warnings.join(" ")).prop("hidden", false);
            } else {
                $warning.prop("hidden", true).text("");
            }

            $panel
                .removeClass("is-loading")
                .toggleClass("is-insufficient", insufficient || remaining < 0 || closed)
                .prop("hidden", false);
        }

        function refreshBalancePreview() {
            const employeeId = $("#leaveApplicationFormEmployee").val();
            const leaveTypeId = $("#leaveApplicationFormType").val();
            const fromDate = $("#leaveApplicationFormFromDate").val();
            if (!employeeId || !leaveTypeId || !fromDate || !config.balancePreviewUrl) {
                resetBalancePreview();
                return;
            }

            const requestId = ++balancePreviewRequestId;
            $("#leaveApplicationBalancePreview").addClass("is-loading").prop("hidden", false);
            ajax({
                url: config.balancePreviewUrl,
                method: "GET",
                data: {
                    employeeId: employeeId,
                    leaveTypeId: leaveTypeId,
                    fromDate: fromDate
                }
            })
                .done(function (data) {
                    if (requestId !== balancePreviewRequestId) {
                        return;
                    }
                    renderBalancePreview(data);
                })
                .fail(function () {
                    if (requestId !== balancePreviewRequestId) {
                        return;
                    }
                    resetBalancePreview();
                });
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
            resetBalancePreview();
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
                refreshBalancePreview();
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
                refreshBalancePreview();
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

        $filterForm.on("globalfilter:reset", function () {
            if (grid) {
                grid.refresh();
            }
        });

        $("#leaveApplicationHalfDay").on("change", function () {
            toggleHalfDayField();
            if (balancePreview) {
                renderBalancePreview(balancePreview);
            }
        });

        $("#leaveApplicationFormEmployee, #leaveApplicationFormType, #leaveApplicationFormFromDate")
            .on("change", refreshBalancePreview);
        $("#leaveApplicationFormToDate").on("change input", function () {
            if (balancePreview) {
                renderBalancePreview(balancePreview);
            }
        });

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

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);