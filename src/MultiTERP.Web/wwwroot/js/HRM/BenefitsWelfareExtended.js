/* =========================================================
 * HRM Employee Benefits & Welfare - pages 6.1 to 8.3
 * Shared grid, CRUD and workflow logic for insurance,
 * medical benefits and employee welfare pages.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) { return; }

    $(function () {
        const MONTHS = ["January", "February", "March", "April", "May", "June",
            "July", "August", "September", "October", "November", "December"];
        const token = App.token();
        const toast = App.toast;
        const ajax = App.ajax;
        const esc = App.escapeHtml;
        const icons = window.AppIcons || { add: "", edit: "", trash: "", view: "" };

        const root = document.querySelector("[data-bw-page]");
        if (!root) { return; }

        function byId(id) { return document.getElementById(id); }
        function v(selector) { return ($(selector).val() || "").toString().trim(); }
        function setVal(selector, value) { $(selector).val(value === null || value === undefined ? "" : value); }
        function numVal(selector) { const n = Number($(selector).val()); return Number.isFinite(n) ? n : 0; }
        function setSelect(selector, value) { $(selector).val(value || ""); if (typeof window.syncSelect2 === "function") { window.syncSelect2(selector); } }
        function fill(selector, items, placeholder) { App.fillSelect($(selector), items, placeholder); }

        function optionItems(list) {
            return (list || []).map(function (x) {
                return { id: x.id, name: x.name + (x.code ? " (" + x.code + ")" : "") };
            });
        }

        function employeeItems(lookups) {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function yearItems(lookups) {
            return ((lookups && lookups.years) || []).map(function (y) { return { id: String(y), name: String(y) }; });
        }

        function monthItems(lookups) {
            return ((lookups && lookups.months) || []).map(function (m) {
                return { id: String(m), name: MONTHS[m - 1] || String(m) };
            });
        }

        function createLookups(gridElement) {
            let cached = null;
            let promise = null;
            return function () {
                if (cached) { return Promise.resolve(cached); }
                if (!promise) {
                    promise = new Promise(function (resolve) {
                        ajax({ url: gridElement.dataset.lookupsUrl, method: "GET" })
                            .done(function (data) { cached = data || {}; resolve(cached); })
                            .fail(function () {
                                promise = null;
                                toast("error", "Failed to load page options.");
                                resolve(null);
                            });
                    });
                }
                return promise;
            };
        }

        function bindFilters(formSelector, resetSelector, getGrid) {
            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const grid = getGrid();
                if (grid) { grid.refresh(); }
            });
            $(resetSelector).on("click", function () {
                $(formSelector).find("select").each(function () {
                    if (this.id && this.id.indexOf("Filter") >= 0) { setSelect("#" + this.id, ""); }
                });
                $(formSelector).find("input[type=text], input[type=search]").val("");
                const grid = getGrid();
                if (grid) { grid.refresh(); }
            });
        }

        function postForm(url, payload, formSelector, buttonSelector, onDone) {
            App.clearFormErrors(formSelector);
            const $button = $(buttonSelector).prop("disabled", true);
            return ajax({
                url: url,
                method: "POST",
                data: $.extend({ __RequestVerificationToken: token }, payload)
            })
                .done(function (response) {
                    onDone(response || {});
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        if (xhr.responseJSON.errors) {
                            App.showFormErrors(xhr.responseJSON, formSelector);
                        } else {
                            toast("error", xhr.responseJSON.message || "Unable to save the record.");
                        }
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to perform this action.");
                    } else {
                        toast("error", "Unable to complete the request.");
                    }
                })
                .always(function () { $button.prop("disabled", false); });
        }

        function setupDelete(gridGetter, opts) {
            let pending = null;
            function ask(row) {
                pending = row;
                $(opts.nameSel).text(opts.nameGetter ? opts.nameGetter(row) : (row.name || "this record"));
                $(opts.errorSel).prop("hidden", true).text("");
                App.openModal($(opts.modalSel));
            }
            $(opts.confirmSel).on("click", function () {
                if (!pending) { return; }
                const target = pending;
                const $button = $(this).prop("disabled", true);
                ajax({ url: opts.url(target), method: "POST", data: { __RequestVerificationToken: token } })
                    .done(function (response) {
                        App.closeModal($(opts.modalSel));
                        pending = null;
                        toast("success", response.message || "Deleted.");
                        const grid = gridGetter();
                        if (grid) { grid.refresh(); }
                    })
                    .fail(function (xhr) {
                        if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                            $(opts.errorSel).text(xhr.responseJSON.message).prop("hidden", false);
                        } else if (xhr.status === 403 || xhr.status === 401) {
                            toast("error", "You do not have permission to delete this record.");
                        } else {
                            toast("error", "Unable to delete the record.");
                        }
                    })
                    .always(function () { $button.prop("disabled", false); });
            });
            return ask;
        }

        function setupActionModal(gridGetter, opts) {
            let pending = null;
            function ask(row, mode) {
                pending = { row: row, mode: mode || "default" };
                $(opts.titleSel).text(typeof opts.title === "function" ? opts.title(row, pending.mode) : opts.title);
                $(opts.messageSel).html(typeof opts.message === "function" ? opts.message(row, pending.mode) : "");
                if (opts.confirmSel) {
                    $(opts.confirmSel).text(typeof opts.confirmText === "function" ? opts.confirmText(row, pending.mode) : (opts.confirmText || "Confirm"));
                }
                $(opts.errorSel).prop("hidden", true).text("");
                App.openModal($(opts.modalSel));
            }
            $(opts.confirmSel).on("click", function () {
                if (!pending) { return; }
                const target = pending;
                const $button = $(this).prop("disabled", true);
                ajax({
                    url: opts.url(target.row, target.mode),
                    method: "POST",
                    data: { __RequestVerificationToken: token }
                })
                    .done(function (response) {
                        App.closeModal($(opts.modalSel));
                        pending = null;
                        toast("success", response.message || "Action completed.");
                        const grid = gridGetter();
                        if (grid) { grid.refresh(); }
                    })
                    .fail(function (xhr) {
                        if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                            $(opts.errorSel).text(xhr.responseJSON.message).prop("hidden", false);
                        } else if (xhr.status === 403 || xhr.status === 401) {
                            toast("error", "You do not have permission to perform this action.");
                        } else {
                            toast("error", "Unable to complete the action.");
                        }
                    })
                    .always(function () { $button.prop("disabled", false); });
            });
            return ask;
        }

        function actionButton(kind, label, icon, onClick) {
            const button = document.createElement("button");
            button.type = "button";
            button.className = "icon-btn " + kind;
            button.title = label;
            button.setAttribute("aria-label", label);
            button.innerHTML = icon;
            button.addEventListener("click", function () { onClick(); });
            return button;
        }

        function actionsWrap(buttons) {
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";
            buttons.forEach(function (b) { if (b) { wrap.appendChild(b); } });
            return wrap;
        }

        function employeeColumn(headerName) {
            return {
                headerName: headerName || "Employee", flex: 1.4, minWidth: 185,
                cellRenderer: function (p) {
                    if (!p.data) { return ""; }
                    const meta = [p.data.employeeNo, p.data.departmentName].filter(Boolean).join(" - ");
                    return "<strong>" + esc(p.data.employeeName || "") + "</strong>" +
                        '<div class="muted">' + esc(meta) + "</div>";
                }
            };
        }

        function moneyColumn(field, headerName, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.85, minWidth: 105,
                valueFormatter: function (p) { return App.formatAmount(p.value); }
            };
        }

        function dateColumn(field, headerName, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.8, minWidth: 105,
                valueFormatter: function (p) { return p.value ? App.formatDate(p.value) : "-"; }
            };
        }

        function statusColumn(field, headerName, tones, flex) {
            return {
                field: field, headerName: headerName, flex: flex || 0.8, minWidth: 105,
                cellRenderer: function (p) {
                    if (!p.data) { return ""; }
                    return App.labelBadge(p.data[field], tones || {}, "muted");
                }
            };
        }

        function searchFilterParams(map) {
            const params = {};
            map.forEach(function (pair) {
                const value = v(pair[1]);
                if (value) { params[pair[0]] = value; }
            });
            return params;
        }

        function actionsColumnFor(canUpdate, canDelete, openForm, askDelete, nameGetter) {
            return App.actionsColumn({
                canUpdate: canUpdate, canDelete: canDelete,
                onEdit: function (row) { openForm(row); },
                onDelete: function (row) { askDelete(row); },
                nameGetter: nameGetter
            });
        }

        // Generic CRUD page initializer shared by setup, entry and approval grids.
        function initCrud(cfg) {
            const gridElement = byId(cfg.gridId);
            if (!gridElement) { return null; }
            const data = gridElement.dataset;
            const canCreate = data.canCreate === "true";
            const canUpdate = data.canUpdate === "true";
            const canDelete = data.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            let grid = null;

            async function openForm(row) {
                if (cfg.applyLookups) {
                    const lookups = await loadLookups();
                    cfg.applyLookups(lookups);
                }
                const form = document.querySelector(cfg.formSelector);
                if (form) { form.reset(); }
                if (cfg.idSelector) { setVal(cfg.idSelector, ""); }
                if (row) {
                    if (cfg.idSelector) { setVal(cfg.idSelector, row.id); }
                    if (cfg.fillForm) { cfg.fillForm(row); }
                } else if (cfg.fillDefaults) {
                    cfg.fillDefaults();
                }
                App.clearFormErrors(cfg.formSelector);
                if (cfg.titleSel) { $(cfg.titleSel).text(row ? cfg.titleEdit : cfg.titleNew); }
                if (cfg.saveSel) { $(cfg.saveSel).text(row ? cfg.saveEdit : cfg.saveNew); }
                App.openModal($(cfg.modalSel));
            }

            let askDelete = null;
            if (cfg.enableDelete !== false && cfg.delete) {
                askDelete = setupDelete(function () { return grid; }, {
                    modalSel: cfg.delete.modalSel,
                    nameSel: cfg.delete.nameSel,
                    errorSel: cfg.delete.errorSel,
                    confirmSel: cfg.delete.confirmSel,
                    url: function (row) { return App.makeUrl(data.deleteUrl, row.id); },
                    nameGetter: cfg.delete.nameGetter
                });
            }

            if (cfg.formSelector) {
                $(cfg.formSelector).on("submit", function (event) {
                    event.preventDefault();
                    const id = cfg.idSelector ? v(cfg.idSelector) : "";
                    postForm(
                        id ? App.makeUrl(data.updateUrl, id) : data.createUrl,
                        cfg.buildPayload(),
                        cfg.formSelector,
                        cfg.saveSel,
                        function (response) {
                            App.closeModal($(cfg.modalSel));
                            toast("success", response.message || "Saved.");
                            if (grid) { grid.refresh(); }
                        });
                });
            }

            const buttons = [];
            if (canCreate && cfg.enableCreate !== false) {
                buttons.push({
                    html: icons.add + "<span>" + cfg.buttonLabel + "</span>",
                    className: "cg-btn cg-btn-primary",
                    title: cfg.buttonTitle || cfg.buttonLabel,
                    onClick: function () { openForm(null); }
                });
            }

            const columnDefs = cfg.columns.slice();
            if (cfg.enableEdit !== false || cfg.enableDelete !== false) {
                columnDefs.push(actionsColumnFor(
                    cfg.enableEdit !== false && canUpdate,
                    cfg.enableDelete !== false && canDelete,
                    openForm,
                    function (row) { if (askDelete) { askDelete(row); } },
                    cfg.delete ? cfg.delete.nameGetter : null));
            }

            grid = window.initGrid(cfg.gridId, {
                title: cfg.gridTitle,
                rowData: function () {
                    return ajax({
                        url: data.listUrl,
                        method: "GET",
                        data: cfg.filterParams ? cfg.filterParams() : {}
                    }).fail(function () { toast("error", cfg.loadError || "Failed to load records."); });
                },
                buttons: buttons,
                columnDefs: columnDefs
            });

            if (cfg.applyLookups) {
                loadLookups().then(function (lookups) { cfg.applyLookups(lookups); });
            }
            if (cfg.filterForm) {
                bindFilters(cfg.filterForm, cfg.filterReset, function () { return grid; });
            }
            return { grid: function () { return grid; }, openForm: openForm };
        }

        // =====================================================
        // 6.1 Insurance Policy Setup
        // =====================================================
        function initInsurancePolicySetup() {
            initCrud({
                gridId: "InsurancePolicySetupGrid",
                gridTitle: "Insurance Policy Setup",
                buttonLabel: "New policy",
                buttonTitle: "Create an insurance policy",
                modalSel: "#insurancePolicyModal",
                formSelector: "#insurancePolicyForm",
                idSelector: "#insurancePolicyId",
                titleSel: "#insurancePolicyModalTitle",
                titleNew: "New insurance policy",
                titleEdit: "Edit insurance policy",
                saveSel: "#insurancePolicySave",
                saveNew: "Create policy",
                saveEdit: "Save changes",
                loadError: "Failed to load insurance policies.",
                fillDefaults: function () {
                    setVal("#insurancePolicyType", "Health Insurance");
                    setVal("#insurancePolicyCoverage", "0");
                    setVal("#insurancePolicyPremium", "0");
                    setVal("#insurancePolicyEmployeeContribution", "0");
                    setVal("#insurancePolicyEmployerContribution", "0");
                    setVal("#insurancePolicyClaimLimit", "0");
                    setVal("#insurancePolicyEligibility", "0");
                    setVal("#insurancePolicyEffectiveFrom", App.localTodayIso());
                    setVal("#insurancePolicyEffectiveTo", "");
                    $("#insurancePolicyIsActive").prop("checked", true);
                },
                fillForm: function (row) {
                    setVal("#insurancePolicyName", row.name || "");
                    setVal("#insurancePolicyCode", row.code || "");
                    setVal("#insurancePolicyType", row.policyType || "Health Insurance");
                    setVal("#insurancePolicyProvider", row.providerName || "");
                    setVal("#insurancePolicyCoverage", row.coverageAmount || 0);
                    setVal("#insurancePolicyPremium", row.annualPremium || 0);
                    setVal("#insurancePolicyEmployeeContribution", row.employeeContribution || 0);
                    setVal("#insurancePolicyEmployerContribution", row.employerContribution || 0);
                    setVal("#insurancePolicyClaimLimit", row.claimLimit || 0);
                    setVal("#insurancePolicyEligibility", row.eligibilityMonths || 0);
                    setVal("#insurancePolicyEffectiveFrom", App.dateOnly(row.effectiveFrom) || App.localTodayIso());
                    setVal("#insurancePolicyEffectiveTo", row.effectiveTo ? App.dateOnly(row.effectiveTo) : "");
                    $("#insurancePolicyIsActive").prop("checked", Boolean(row.isActive));
                    setVal("#insurancePolicyDescription", row.description || "");
                },
                buildPayload: function () {
                    return {
                        Name: v("#insurancePolicyName"),
                        Code: v("#insurancePolicyCode"),
                        PolicyType: v("#insurancePolicyType"),
                        ProviderName: v("#insurancePolicyProvider"),
                        CoverageAmount: numVal("#insurancePolicyCoverage"),
                        AnnualPremium: numVal("#insurancePolicyPremium"),
                        EmployeeContribution: numVal("#insurancePolicyEmployeeContribution"),
                        EmployerContribution: numVal("#insurancePolicyEmployerContribution"),
                        ClaimLimit: numVal("#insurancePolicyClaimLimit"),
                        EligibilityMonths: numVal("#insurancePolicyEligibility"),
                        EffectiveFrom: v("#insurancePolicyEffectiveFrom"),
                        EffectiveTo: v("#insurancePolicyEffectiveTo") || null,
                        IsActive: $("#insurancePolicyIsActive").is(":checked"),
                        Description: v("#insurancePolicyDescription")
                    };
                },
                delete: {
                    modalSel: "#deleteInsurancePolicyModal",
                    nameSel: "#deleteInsurancePolicyName",
                    errorSel: "#deleteInsurancePolicyError",
                    confirmSel: "#confirmDeleteInsurancePolicy",
                    nameGetter: function (row) { return row.name || "insurance policy"; }
                },
                columns: [
                    {
                        field: "name", headerName: "Policy", flex: 1.4, minWidth: 190,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + " - " + esc(p.data.providerName || "") + "</div>";
                        }
                    },
                    { field: "policyType", headerName: "Policy type", flex: 0.95, minWidth: 125 },
                    moneyColumn("coverageAmount", "Coverage"),
                    moneyColumn("annualPremium", "Annual premium"),
                    moneyColumn("employeeContribution", "Employee share"),
                    moneyColumn("employerContribution", "Employer share"),
                    moneyColumn("claimLimit", "Claim limit"),
                    { field: "eligibilityMonths", headerName: "Eligibility (months)", flex: 0.75, minWidth: 110 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    }
                ]
            });
        }

        // =====================================================
        // 6.2 Employee Insurance Enrollment
        // =====================================================
        function initEmployeeInsuranceEnrollment() {
            const gridElement = byId("EmployeeInsuranceEnrollmentGrid");
            if (!gridElement) { return; }
            let gridRef = null;
            const canUpdate = gridElement.dataset.canUpdate === "true";
            const actionModal = setupActionModal(function () { return gridRef; }, {
                modalSel: "#enrollmentActionModal",
                titleSel: "#enrollmentActionTitle",
                messageSel: "#enrollmentActionMessage",
                errorSel: "#enrollmentActionError",
                confirmSel: "#enrollmentActionConfirm",
                title: function (row, mode) { return mode === "approve" ? "Approve insurance enrollment" : "Cancel insurance enrollment"; },
                message: function (row) {
                    return "Enrollment <strong>" + esc(row.enrollmentNo || "") + "</strong> for <strong>" + esc(row.employeeName || "") + "</strong> under " +
                        esc(row.policyName || "selected policy") + ".";
                },
                confirmText: function (row, mode) { return mode === "approve" ? "Approve enrollment" : "Cancel enrollment"; },
                url: function (row, mode) {
                    return App.makeUrl(mode === "approve" ? gridElement.dataset.approveUrl : gridElement.dataset.cancelUrl, row.id);
                }
            });

            const page = initCrud({
                gridId: "EmployeeInsuranceEnrollmentGrid",
                gridTitle: "Employee Insurance Enrollment",
                buttonLabel: "New enrollment",
                buttonTitle: "Enroll an employee under an insurance policy",
                modalSel: "#enrollmentModal",
                formSelector: "#enrollmentForm",
                idSelector: "#enrollmentId",
                titleSel: "#enrollmentModalTitle",
                titleNew: "New insurance enrollment",
                titleEdit: "Edit insurance enrollment",
                saveSel: "#enrollmentSave",
                saveNew: "Create enrollment",
                saveEdit: "Save changes",
                loadError: "Failed to load insurance enrollments.",
                filterForm: "#enrollmentFilterForm",
                filterReset: "#enrollmentReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["branchId", "#enrollmentFilterBranch"],
                        ["policyId", "#enrollmentFilterPolicy"],
                        ["status", "#enrollmentFilterStatus"],
                        ["search", "#enrollmentFilterSearch"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#enrollmentFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#enrollmentFilterPolicy", optionItems(lookups.insurancePolicies), "All policies");
                    fill("#enrollmentEmployee", employeeItems(lookups), "Select employee");
                    fill("#enrollmentBranch", optionItems(lookups.branches), "Employee default company");
                    fill("#enrollmentPolicy", optionItems(lookups.insurancePolicies), "Select insurance policy");
                },
                fillDefaults: function () {
                    setVal("#enrollmentEnrollmentNo", "");
                    setSelect("#enrollmentEmployee", "");
                    setSelect("#enrollmentBranch", "");
                    setSelect("#enrollmentPolicy", "");
                    setVal("#enrollmentDate", App.localTodayIso());
                    setVal("#enrollmentEffectiveFrom", App.localTodayIso());
                    setVal("#enrollmentEffectiveTo", "");
                    setVal("#enrollmentCoverage", "0");
                    setVal("#enrollmentEmployeeContribution", "0");
                    setVal("#enrollmentEmployerContribution", "0");
                    setVal("#enrollmentNomineeName", "");
                    setVal("#enrollmentNomineeRelation", "");
                    setVal("#enrollmentRemarks", "");
                },
                fillForm: function (row) {
                    setVal("#enrollmentEnrollmentNo", row.enrollmentNo || "");
                    setSelect("#enrollmentEmployee", row.employeeId || "");
                    setSelect("#enrollmentBranch", row.branchId || "");
                    setSelect("#enrollmentPolicy", row.insurancePolicySetupId || "");
                    setVal("#enrollmentDate", App.dateOnly(row.enrollmentDate) || App.localTodayIso());
                    setVal("#enrollmentEffectiveFrom", App.dateOnly(row.effectiveFrom) || App.localTodayIso());
                    setVal("#enrollmentEffectiveTo", row.effectiveTo ? App.dateOnly(row.effectiveTo) : "");
                    setVal("#enrollmentCoverage", row.coverageAmount || 0);
                    setVal("#enrollmentEmployeeContribution", row.employeeContribution || 0);
                    setVal("#enrollmentEmployerContribution", row.employerContribution || 0);
                    setVal("#enrollmentNomineeName", row.nomineeName || "");
                    setVal("#enrollmentNomineeRelation", row.nomineeRelation || "");
                    setVal("#enrollmentRemarks", row.remarks || "");
                },
                buildPayload: function () {
                    return {
                        EnrollmentNo: v("#enrollmentEnrollmentNo") || null,
                        EmployeeId: v("#enrollmentEmployee"),
                        BranchId: v("#enrollmentBranch") || null,
                        InsurancePolicySetupId: v("#enrollmentPolicy") || null,
                        EnrollmentDate: v("#enrollmentDate"),
                        EffectiveFrom: v("#enrollmentEffectiveFrom"),
                        EffectiveTo: v("#enrollmentEffectiveTo") || null,
                        CoverageAmount: numVal("#enrollmentCoverage"),
                        EmployeeContribution: numVal("#enrollmentEmployeeContribution"),
                        EmployerContribution: numVal("#enrollmentEmployerContribution"),
                        NomineeName: v("#enrollmentNomineeName") || null,
                        NomineeRelation: v("#enrollmentNomineeRelation") || null,
                        Remarks: v("#enrollmentRemarks") || null
                    };
                },
                delete: {
                    modalSel: "#deleteEnrollmentModal",
                    nameSel: "#deleteEnrollmentName",
                    errorSel: "#deleteEnrollmentError",
                    confirmSel: "#confirmDeleteEnrollment",
                    nameGetter: function (row) { return row.enrollmentNo || "insurance enrollment"; }
                },
                columns: [
                    {
                        field: "enrollmentNo", headerName: "Enrollment", flex: 1.1, minWidth: 150,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.enrollmentNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.enrollmentDate ? App.formatDate(p.data.enrollmentDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    {
                        field: "policyName", headerName: "Policy", flex: 1.2, minWidth: 160,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.policyName || "-") + "</strong>" +
                                '<div class="muted">' + esc([p.data.policyCode, p.data.policyType].filter(Boolean).join(" - ")) + "</div>";
                        }
                    },
                    moneyColumn("coverageAmount", "Coverage"),
                    moneyColumn("employeeContribution", "Employee share"),
                    moneyColumn("employerContribution", "Employer share"),
                    { field: "nomineeName", headerName: "Nominee", flex: 0.95, minWidth: 125 },
                    dateColumn("effectiveFrom", "Effective from"),
                    statusColumn("status", "Status", { Pending: "warning", Active: "success", Cancelled: "muted" }),
                    {
                        headerName: "Workflow", flex: 0.7, minWidth: 95,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const row = p.data;
                            if (!canUpdate) { return '<span class="muted">-</span>'; }
                            const list = [];
                            if (row.status === "Pending") {
                                list.push(actionButton("icon-btn-view", "Approve insurance enrollment", '<i class="fa-solid fa-check" aria-hidden="true"></i>', function () { actionModal(row, "approve"); }));
                            }
                            if (row.status === "Pending" || row.status === "Active") {
                                list.push(actionButton("icon-btn-delete", "Cancel insurance enrollment", '<i class="fa-solid fa-ban" aria-hidden="true"></i>', function () { actionModal(row, "cancel"); }));
                            }
                            return list.length ? actionsWrap(list) : '<span class="muted">-</span>';
                        }
                    }
                ]
            });
            if (page) { gridRef = page.grid(); }
        }

        // =====================================================
        // 6.3 Insurance Claim
        // =====================================================
        function initInsuranceClaim() {
            const gridElement = byId("InsuranceClaimGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canUpdate = cfg.canUpdate === "true";
            let gridRef = null;
            let pendingDecision = null;
            let pendingSettlement = null;

            function openDecision(row, mode) {
                pendingDecision = { row: row, mode: mode };
                const approve = mode === "approve";
                $("#claimDecisionTitle").text(approve ? "Approve insurance claim" : "Reject insurance claim");
                $("#claimDecisionConfirm").text(approve ? "Approve claim" : "Reject claim")
                    .toggleClass("btn-danger", !approve).toggleClass("btn-primary", approve);
                $("#claimDecisionAmountWrap").toggle(approve);
                setVal("#claimDecisionApprovedAmount", approve ? (row.approvedAmount || row.claimAmount || 0) : 0);
                setVal("#claimDecisionRemarks", "");
                $("#claimDecisionSummary").html(
                    "<strong>" + esc(row.claimNo || "claim") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Type: " + esc(row.claimType || "") + " | Claim amount: " + esc(App.formatAmount(row.claimAmount)) +
                    "<br />Provider: " + esc(row.providerName || "-"));
                App.clearFormErrors("#claimDecisionForm");
                App.openModal($("#claimDecisionModal"));
            }

            $("#claimDecisionForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingDecision) { return; }
                const target = pendingDecision;
                const url = App.makeUrl(target.mode === "approve" ? cfg.approveUrl : cfg.rejectUrl, target.row.id);
                postForm(url, {
                    ApprovedAmount: target.mode === "approve" ? numVal("#claimDecisionApprovedAmount") : 0,
                    Remarks: v("#claimDecisionRemarks")
                }, "#claimDecisionForm", "#claimDecisionConfirm", function (response) {
                    App.closeModal($("#claimDecisionModal"));
                    pendingDecision = null;
                    toast("success", response.message || "Claim decision saved.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            function openSettlement(row) {
                pendingSettlement = row;
                setVal("#claimSettlementReference", "");
                setVal("#claimSettlementRemarks", "");
                $("#claimSettlementSummary").html(
                    "<strong>" + esc(row.claimNo || "claim") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Approved amount: " + esc(App.formatAmount(row.approvedAmount || 0)));
                App.clearFormErrors("#claimSettlementForm");
                App.openModal($("#claimSettlementModal"));
            }

            $("#claimSettlementForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingSettlement) { return; }
                const target = pendingSettlement;
                postForm(App.makeUrl(cfg.settleUrl, target.id), {
                    ReferenceNo: v("#claimSettlementReference"),
                    Remarks: v("#claimSettlementRemarks")
                }, "#claimSettlementForm", "#claimSettlementConfirm", function (response) {
                    App.closeModal($("#claimSettlementModal"));
                    pendingSettlement = null;
                    toast("success", response.message || "Insurance claim settled.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            const page = initCrud({
                gridId: "InsuranceClaimGrid",
                gridTitle: "Insurance Claims",
                buttonLabel: "New claim",
                buttonTitle: "Record an insurance claim",
                modalSel: "#insuranceClaimModal",
                formSelector: "#insuranceClaimForm",
                idSelector: "#insuranceClaimId",
                titleSel: "#insuranceClaimModalTitle",
                titleNew: "New insurance claim",
                titleEdit: "Edit insurance claim",
                saveSel: "#insuranceClaimSave",
                saveNew: "Create claim",
                saveEdit: "Save changes",
                loadError: "Failed to load insurance claims.",
                filterForm: "#insuranceClaimFilterForm",
                filterReset: "#insuranceClaimReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["status", "#insuranceClaimFilterStatus"],
                        ["branchId", "#insuranceClaimFilterBranch"],
                        ["employeeId", "#insuranceClaimFilterEmployee"],
                        ["claimType", "#insuranceClaimFilterType"],
                        ["search", "#insuranceClaimFilterSearch"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#insuranceClaimFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#insuranceClaimFilterEmployee", employeeItems(lookups), "All employees");
                    fill("#insuranceClaimEmployee", employeeItems(lookups), "Select employee");
                    fill("#insuranceClaimBranch", optionItems(lookups.branches), "Employee default company");
                    fill("#insuranceClaimPolicy", optionItems(lookups.insurancePolicies), "Select insurance policy");
                    fill("#insuranceClaimEnrollment", (lookups.insuranceEnrollments || []).map(function (x) {
                        return { id: x.id, name: x.enrollmentNo + " - " + x.employeeNo + " " + x.employeeName + (x.policyName ? " (" + x.policyName + ")" : "") };
                    }), "Select enrollment (optional)");
                },
                fillDefaults: function () {
                    setVal("#insuranceClaimClaimNo", "");
                    setSelect("#insuranceClaimEmployee", "");
                    setSelect("#insuranceClaimBranch", "");
                    setSelect("#insuranceClaimEnrollment", "");
                    setSelect("#insuranceClaimPolicy", "");
                    setVal("#insuranceClaimDate", App.localTodayIso());
                    setVal("#insuranceClaimIncidentDate", App.localTodayIso());
                    setVal("#insuranceClaimType", "Hospitalization");
                    setVal("#insuranceClaimProvider", "");
                    setVal("#insuranceClaimDiagnosis", "");
                    setVal("#insuranceClaimAmount", "0");
                    setVal("#insuranceClaimRemarks", "");
                },
                fillForm: function (row) {
                    setVal("#insuranceClaimClaimNo", row.claimNo || "");
                    setSelect("#insuranceClaimEmployee", row.employeeId || "");
                    setSelect("#insuranceClaimBranch", row.branchId || "");
                    setSelect("#insuranceClaimEnrollment", row.employeeInsuranceEnrollmentId || "");
                    setSelect("#insuranceClaimPolicy", row.insurancePolicySetupId || "");
                    setVal("#insuranceClaimDate", App.dateOnly(row.claimDate) || App.localTodayIso());
                    setVal("#insuranceClaimIncidentDate", App.dateOnly(row.incidentDate) || App.localTodayIso());
                    setVal("#insuranceClaimType", row.claimType || "Hospitalization");
                    setVal("#insuranceClaimProvider", row.providerName || "");
                    setVal("#insuranceClaimDiagnosis", row.diagnosis || "");
                    setVal("#insuranceClaimAmount", row.claimAmount || 0);
                    setVal("#insuranceClaimRemarks", row.remarks || "");
                },
                buildPayload: function () {
                    return {
                        ClaimNo: v("#insuranceClaimClaimNo") || null,
                        EmployeeId: v("#insuranceClaimEmployee"),
                        BranchId: v("#insuranceClaimBranch") || null,
                        EmployeeInsuranceEnrollmentId: v("#insuranceClaimEnrollment") || null,
                        InsurancePolicySetupId: v("#insuranceClaimPolicy") || null,
                        ClaimDate: v("#insuranceClaimDate"),
                        IncidentDate: v("#insuranceClaimIncidentDate"),
                        ClaimType: v("#insuranceClaimType"),
                        ProviderName: v("#insuranceClaimProvider"),
                        Diagnosis: v("#insuranceClaimDiagnosis"),
                        ClaimAmount: numVal("#insuranceClaimAmount"),
                        Remarks: v("#insuranceClaimRemarks") || null
                    };
                },
                delete: {
                    modalSel: "#deleteInsuranceClaimModal",
                    nameSel: "#deleteInsuranceClaimName",
                    errorSel: "#deleteInsuranceClaimError",
                    confirmSel: "#confirmDeleteInsuranceClaim",
                    nameGetter: function (row) { return row.claimNo || "insurance claim"; }
                },
                columns: [
                    {
                        field: "claimNo", headerName: "Claim", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.claimNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.claimDate ? App.formatDate(p.data.claimDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    { field: "claimType", headerName: "Type", flex: 0.85, minWidth: 115 },
                    {
                        field: "providerName", headerName: "Provider", flex: 1.1, minWidth: 150,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return esc(p.data.providerName || "") +
                                '<div class="muted">' + esc(p.data.enrollmentNo || p.data.policyName || "") + "</div>";
                        }
                    },
                    moneyColumn("claimAmount", "Claim amount"),
                    moneyColumn("approvedAmount", "Approved amount"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Settled: "success" }),
                    {
                        headerName: "Workflow", flex: 0.75, minWidth: 95,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const row = p.data;
                            if (!canUpdate) { return '<span class="muted">-</span>'; }
                            const list = [];
                            if (row.status === "Pending") {
                                list.push(actionButton("icon-btn-view", "Approve insurance claim", '<i class="fa-solid fa-check" aria-hidden="true"></i>', function () { openDecision(row, "approve"); }));
                                list.push(actionButton("icon-btn-delete", "Reject insurance claim", '<i class="fa-solid fa-xmark" aria-hidden="true"></i>', function () { openDecision(row, "reject"); }));
                            }
                            if (row.status === "Approved") {
                                list.push(actionButton("icon-btn-view", "Settle insurance claim", '<i class="fa-solid fa-money-bill-wave" aria-hidden="true"></i>', function () { openSettlement(row); }));
                            }
                            return list.length ? actionsWrap(list) : '<span class="muted">-</span>';
                        }
                    }
                ]
            });
            if (page) { gridRef = page.grid(); }
        }

        // =====================================================
        // 7.1 Medical Benefit Setup
        // =====================================================
        function initMedicalBenefitSetup() {
            initCrud({
                gridId: "MedicalBenefitSetupGrid",
                gridTitle: "Medical Benefit Setup",
                buttonLabel: "New benefit plan",
                buttonTitle: "Create a medical benefit plan",
                modalSel: "#medicalBenefitModal",
                formSelector: "#medicalBenefitForm",
                idSelector: "#medicalBenefitId",
                titleSel: "#medicalBenefitModalTitle",
                titleNew: "New medical benefit plan",
                titleEdit: "Edit medical benefit plan",
                saveSel: "#medicalBenefitSave",
                saveNew: "Create plan",
                saveEdit: "Save changes",
                loadError: "Failed to load medical benefit plans.",
                fillDefaults: function () {
                    setVal("#medicalBenefitType", "Outpatient");
                    setVal("#medicalBenefitAnnualLimit", "0");
                    setVal("#medicalBenefitPerVisitLimit", "0");
                    setVal("#medicalBenefitCoveragePercent", "100");
                    setVal("#medicalBenefitEligibility", "0");
                    setVal("#medicalBenefitEffectiveFrom", App.localTodayIso());
                    $("#medicalBenefitIsActive").prop("checked", true);
                },
                fillForm: function (row) {
                    setVal("#medicalBenefitName", row.name || "");
                    setVal("#medicalBenefitCode", row.code || "");
                    setVal("#medicalBenefitType", row.benefitType || "Outpatient");
                    setVal("#medicalBenefitAnnualLimit", row.annualLimit || 0);
                    setVal("#medicalBenefitPerVisitLimit", row.perVisitLimit || 0);
                    setVal("#medicalBenefitCoveragePercent", row.coveragePercent === undefined ? 100 : row.coveragePercent);
                    setVal("#medicalBenefitEligibility", row.eligibilityMonths || 0);
                    setVal("#medicalBenefitEffectiveFrom", App.dateOnly(row.effectiveFrom) || App.localTodayIso());
                    $("#medicalBenefitIsActive").prop("checked", Boolean(row.isActive));
                    setVal("#medicalBenefitDescription", row.description || "");
                },
                buildPayload: function () {
                    return {
                        Name: v("#medicalBenefitName"),
                        Code: v("#medicalBenefitCode"),
                        BenefitType: v("#medicalBenefitType"),
                        AnnualLimit: numVal("#medicalBenefitAnnualLimit"),
                        PerVisitLimit: numVal("#medicalBenefitPerVisitLimit"),
                        CoveragePercent: numVal("#medicalBenefitCoveragePercent"),
                        EligibilityMonths: numVal("#medicalBenefitEligibility"),
                        EffectiveFrom: v("#medicalBenefitEffectiveFrom"),
                        IsActive: $("#medicalBenefitIsActive").is(":checked"),
                        Description: v("#medicalBenefitDescription")
                    };
                },
                delete: {
                    modalSel: "#deleteMedicalBenefitModal",
                    nameSel: "#deleteMedicalBenefitName",
                    errorSel: "#deleteMedicalBenefitError",
                    confirmSel: "#confirmDeleteMedicalBenefit",
                    nameGetter: function (row) { return row.name || "medical benefit plan"; }
                },
                columns: [
                    {
                        field: "name", headerName: "Benefit plan", flex: 1.4, minWidth: 190,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + "</div>";
                        }
                    },
                    { field: "benefitType", headerName: "Benefit type", flex: 0.95, minWidth: 125 },
                    moneyColumn("annualLimit", "Annual limit"),
                    moneyColumn("perVisitLimit", "Per-visit limit"),
                    {
                        field: "coveragePercent", headerName: "Coverage", flex: 0.7, minWidth: 95,
                        valueFormatter: function (p) { return App.formatQty(p.value) + "%"; }
                    },
                    { field: "eligibilityMonths", headerName: "Eligibility (months)", flex: 0.75, minWidth: 110 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    }
                ]
            });
        }

        // =====================================================
        // 7.2 Medical Claim Entry
        // =====================================================
        function initMedicalClaimEntry() {
            initCrud({
                gridId: "MedicalClaimEntryGrid",
                gridTitle: "Medical Claim Entry",
                buttonLabel: "New medical claim",
                buttonTitle: "Enter a medical expense claim",
                modalSel: "#medicalClaimModal",
                formSelector: "#medicalClaimForm",
                idSelector: "#medicalClaimId",
                titleSel: "#medicalClaimModalTitle",
                titleNew: "New medical claim",
                titleEdit: "Edit medical claim",
                saveSel: "#medicalClaimSave",
                saveNew: "Create claim",
                saveEdit: "Save changes",
                loadError: "Failed to load medical claims.",
                filterForm: "#medicalClaimFilterForm",
                filterReset: "#medicalClaimReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["claimYear", "#medicalClaimFilterYear"],
                        ["branchId", "#medicalClaimFilterBranch"],
                        ["employeeId", "#medicalClaimFilterEmployee"],
                        ["benefitId", "#medicalClaimFilterBenefit"],
                        ["status", "#medicalClaimFilterStatus"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#medicalClaimFilterYear", yearItems(lookups), "All years");
                    fill("#medicalClaimFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#medicalClaimFilterEmployee", employeeItems(lookups), "All employees");
                    fill("#medicalClaimFilterBenefit", optionItems(lookups.medicalBenefits), "All benefit plans");
                    fill("#medicalClaimEmployee", employeeItems(lookups), "Select employee");
                    fill("#medicalClaimBranch", optionItems(lookups.branches), "Employee default company");
                    fill("#medicalClaimBenefit", optionItems(lookups.medicalBenefits), "Select medical benefit plan");
                },
                fillDefaults: function () {
                    setVal("#medicalClaimClaimNo", "");
                    setSelect("#medicalClaimEmployee", "");
                    setSelect("#medicalClaimBranch", "");
                    setSelect("#medicalClaimBenefit", "");
                    setVal("#medicalClaimDate", App.localTodayIso());
                    setVal("#medicalClaimTreatmentDate", App.localTodayIso());
                    setVal("#medicalClaimType", "Outpatient");
                    setVal("#medicalClaimProvider", "");
                    setVal("#medicalClaimDiagnosis", "");
                    setVal("#medicalClaimPatientName", "");
                    setVal("#medicalClaimAmount", "0");
                    setVal("#medicalClaimRemarks", "");
                },
                fillForm: function (row) {
                    setVal("#medicalClaimClaimNo", row.claimNo || "");
                    setSelect("#medicalClaimEmployee", row.employeeId || "");
                    setSelect("#medicalClaimBranch", row.branchId || "");
                    setSelect("#medicalClaimBenefit", row.medicalBenefitSetupId || "");
                    setVal("#medicalClaimDate", App.dateOnly(row.claimDate) || App.localTodayIso());
                    setVal("#medicalClaimTreatmentDate", App.dateOnly(row.treatmentDate) || App.localTodayIso());
                    setVal("#medicalClaimType", row.claimType || "Outpatient");
                    setVal("#medicalClaimProvider", row.providerName || "");
                    setVal("#medicalClaimDiagnosis", row.diagnosis || "");
                    setVal("#medicalClaimPatientName", row.patientName || "");
                    setVal("#medicalClaimAmount", row.claimAmount || 0);
                    setVal("#medicalClaimRemarks", row.remarks || "");
                },
                buildPayload: function () {
                    return {
                        ClaimNo: v("#medicalClaimClaimNo") || null,
                        EmployeeId: v("#medicalClaimEmployee"),
                        BranchId: v("#medicalClaimBranch") || null,
                        MedicalBenefitSetupId: v("#medicalClaimBenefit") || null,
                        ClaimDate: v("#medicalClaimDate"),
                        TreatmentDate: v("#medicalClaimTreatmentDate"),
                        ClaimType: v("#medicalClaimType"),
                        ProviderName: v("#medicalClaimProvider"),
                        Diagnosis: v("#medicalClaimDiagnosis"),
                        PatientName: v("#medicalClaimPatientName") || null,
                        ClaimAmount: numVal("#medicalClaimAmount"),
                        Remarks: v("#medicalClaimRemarks") || null
                    };
                },
                delete: {
                    modalSel: "#deleteMedicalClaimModal",
                    nameSel: "#deleteMedicalClaimName",
                    errorSel: "#deleteMedicalClaimError",
                    confirmSel: "#confirmDeleteMedicalClaim",
                    nameGetter: function (row) { return row.claimNo || "medical claim"; }
                },
                columns: [
                    {
                        field: "claimNo", headerName: "Claim", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.claimNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.claimDate ? App.formatDate(p.data.claimDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    {
                        field: "benefitName", headerName: "Benefit plan", flex: 1.1, minWidth: 150,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return esc(p.data.benefitName || "-") +
                                '<div class="muted">' + esc(p.data.claimType || "") + "</div>";
                        }
                    },
                    { field: "providerName", headerName: "Provider", flex: 1.1, minWidth: 150 },
                    moneyColumn("claimAmount", "Claim amount"),
                    moneyColumn("approvedAmount", "Approved amount"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Paid: "success" }),
                    dateColumn("treatmentDate", "Treatment date")
                ]
            });
        }

        // =====================================================
        // 7.3 Medical Claim Approval
        // =====================================================
        function initMedicalClaimApproval() {
            const gridElement = byId("MedicalClaimApprovalGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canUpdate = cfg.canUpdate === "true";
            let gridRef = null;
            let pendingDecision = null;
            let pendingPayment = null;

            function openDecision(row, mode) {
                pendingDecision = { row: row, mode: mode };
                const approve = mode === "approve";
                $("#medicalDecisionTitle").text(approve ? "Approve medical claim" : "Reject medical claim");
                $("#medicalDecisionConfirm").text(approve ? "Approve claim" : "Reject claim")
                    .toggleClass("btn-danger", !approve).toggleClass("btn-primary", approve);
                $("#medicalDecisionAmountWrap").toggle(approve);
                setVal("#medicalDecisionApprovedAmount", approve ? (row.approvedAmount || row.claimAmount || 0) : 0);
                setVal("#medicalDecisionRemarks", "");
                $("#medicalDecisionSummary").html(
                    "<strong>" + esc(row.claimNo || "claim") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Type: " + esc(row.claimType || "") + " | Claim amount: " + esc(App.formatAmount(row.claimAmount)) +
                    "<br />Provider: " + esc(row.providerName || "-"));
                App.clearFormErrors("#medicalDecisionForm");
                App.openModal($("#medicalDecisionModal"));
            }

            $("#medicalDecisionForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingDecision) { return; }
                const target = pendingDecision;
                const url = App.makeUrl(target.mode === "approve" ? cfg.approveUrl : cfg.rejectUrl, target.row.id);
                postForm(url, {
                    ApprovedAmount: target.mode === "approve" ? numVal("#medicalDecisionApprovedAmount") : 0,
                    Remarks: v("#medicalDecisionRemarks")
                }, "#medicalDecisionForm", "#medicalDecisionConfirm", function (response) {
                    App.closeModal($("#medicalDecisionModal"));
                    pendingDecision = null;
                    toast("success", response.message || "Medical claim decision saved.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            function openPayment(row) {
                pendingPayment = row;
                setVal("#medicalPaymentReference", "");
                setVal("#medicalPaymentRemarks", "");
                $("#medicalPaymentSummary").html(
                    "<strong>" + esc(row.claimNo || "claim") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Approved amount: " + esc(App.formatAmount(row.approvedAmount || 0)));
                App.clearFormErrors("#medicalPaymentForm");
                App.openModal($("#medicalPaymentModal"));
            }

            $("#medicalPaymentForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingPayment) { return; }
                const target = pendingPayment;
                postForm(App.makeUrl(cfg.markPaidUrl, target.id), {
                    PaymentReference: v("#medicalPaymentReference"),
                    Remarks: v("#medicalPaymentRemarks")
                }, "#medicalPaymentForm", "#medicalPaymentConfirm", function (response) {
                    App.closeModal($("#medicalPaymentModal"));
                    pendingPayment = null;
                    toast("success", response.message || "Medical claim marked as paid.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            const page = initCrud({
                gridId: "MedicalClaimApprovalGrid",
                gridTitle: "Medical Claim Approval",
                enableCreate: false,
                enableEdit: false,
                enableDelete: false,
                filterForm: "#medicalApprovalFilterForm",
                filterReset: "#medicalApprovalReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["claimYear", "#medicalApprovalFilterYear"],
                        ["branchId", "#medicalApprovalFilterBranch"],
                        ["employeeId", "#medicalApprovalFilterEmployee"],
                        ["benefitId", "#medicalApprovalFilterBenefit"],
                        ["status", "#medicalApprovalFilterStatus"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#medicalApprovalFilterYear", yearItems(lookups), "All years");
                    fill("#medicalApprovalFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#medicalApprovalFilterEmployee", employeeItems(lookups), "All employees");
                    fill("#medicalApprovalFilterBenefit", optionItems(lookups.medicalBenefits), "All benefit plans");
                },
                columns: [
                    {
                        field: "claimNo", headerName: "Claim", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.claimNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.claimDate ? App.formatDate(p.data.claimDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    {
                        field: "benefitName", headerName: "Benefit plan", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return esc(p.data.benefitName || "-") +
                                '<div class="muted">' + esc(p.data.claimType || "") + "</div>";
                        }
                    },
                    { field: "providerName", headerName: "Provider", flex: 1.05, minWidth: 145 },
                    moneyColumn("claimAmount", "Claim amount"),
                    moneyColumn("approvedAmount", "Approved amount"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Paid: "success" }),
                    {
                        headerName: "Actions", flex: 0.7, minWidth: 95,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const row = p.data;
                            if (!canUpdate) { return '<span class="muted">-</span>'; }
                            const list = [];
                            if (row.status === "Pending") {
                                list.push(actionButton("icon-btn-view", "Approve medical claim", '<i class="fa-solid fa-check" aria-hidden="true"></i>', function () { openDecision(row, "approve"); }));
                                list.push(actionButton("icon-btn-delete", "Reject medical claim", '<i class="fa-solid fa-xmark" aria-hidden="true"></i>', function () { openDecision(row, "reject"); }));
                            }
                            if (row.status === "Approved") {
                                list.push(actionButton("icon-btn-view", "Mark medical claim paid", '<i class="fa-solid fa-money-bill-wave" aria-hidden="true"></i>', function () { openPayment(row); }));
                            }
                            return list.length ? actionsWrap(list) : '<span class="muted">-</span>';
                        }
                    }
                ]
            });
            if (page) { gridRef = page.grid(); }
        }

        // =====================================================
        // 8.1 Welfare Fund Setup
        // =====================================================
        function initWelfareFundSetup() {
            initCrud({
                gridId: "WelfareFundSetupGrid",
                gridTitle: "Welfare Fund Setup",
                buttonLabel: "New fund",
                buttonTitle: "Create a welfare fund",
                modalSel: "#welfareFundModal",
                formSelector: "#welfareFundForm",
                idSelector: "#welfareFundId",
                titleSel: "#welfareFundModalTitle",
                titleNew: "New welfare fund",
                titleEdit: "Edit welfare fund",
                saveSel: "#welfareFundSave",
                saveNew: "Create fund",
                saveEdit: "Save changes",
                loadError: "Failed to load welfare funds.",
                fillDefaults: function () {
                    setVal("#welfareFundType", "General Welfare");
                    setVal("#welfareFundEmployeeContribution", "0");
                    setVal("#welfareFundEmployerContribution", "0");
                    setVal("#welfareFundOpeningBalance", "0");
                    setVal("#welfareFundMaxAssistance", "0");
                    setVal("#welfareFundEligibility", "0");
                    setVal("#welfareFundEffectiveFrom", App.localTodayIso());
                    $("#welfareFundIsActive").prop("checked", true);
                },
                fillForm: function (row) {
                    setVal("#welfareFundName", row.name || "");
                    setVal("#welfareFundCode", row.code || "");
                    setVal("#welfareFundType", row.fundType || "General Welfare");
                    setVal("#welfareFundEmployeeContribution", row.monthlyEmployeeContribution || 0);
                    setVal("#welfareFundEmployerContribution", row.monthlyEmployerContribution || 0);
                    setVal("#welfareFundOpeningBalance", row.openingBalance || 0);
                    setVal("#welfareFundMaxAssistance", row.maximumAssistanceAmount || 0);
                    setVal("#welfareFundEligibility", row.eligibilityMonths || 0);
                    setVal("#welfareFundEffectiveFrom", App.dateOnly(row.effectiveFrom) || App.localTodayIso());
                    $("#welfareFundIsActive").prop("checked", Boolean(row.isActive));
                    setVal("#welfareFundDescription", row.description || "");
                },
                buildPayload: function () {
                    return {
                        Name: v("#welfareFundName"),
                        Code: v("#welfareFundCode"),
                        FundType: v("#welfareFundType"),
                        MonthlyEmployeeContribution: numVal("#welfareFundEmployeeContribution"),
                        MonthlyEmployerContribution: numVal("#welfareFundEmployerContribution"),
                        OpeningBalance: numVal("#welfareFundOpeningBalance"),
                        MaximumAssistanceAmount: numVal("#welfareFundMaxAssistance"),
                        EligibilityMonths: numVal("#welfareFundEligibility"),
                        EffectiveFrom: v("#welfareFundEffectiveFrom"),
                        IsActive: $("#welfareFundIsActive").is(":checked"),
                        Description: v("#welfareFundDescription")
                    };
                },
                delete: {
                    modalSel: "#deleteWelfareFundModal",
                    nameSel: "#deleteWelfareFundName",
                    errorSel: "#deleteWelfareFundError",
                    confirmSel: "#confirmDeleteWelfareFund",
                    nameGetter: function (row) { return row.name || "welfare fund"; }
                },
                columns: [
                    {
                        field: "name", headerName: "Welfare fund", flex: 1.4, minWidth: 190,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + "</div>";
                        }
                    },
                    { field: "fundType", headerName: "Fund type", flex: 0.95, minWidth: 125 },
                    moneyColumn("monthlyEmployeeContribution", "Employee / month"),
                    moneyColumn("monthlyEmployerContribution", "Employer / month"),
                    moneyColumn("openingBalance", "Opening balance"),
                    moneyColumn("maximumAssistanceAmount", "Max assistance"),
                    { field: "eligibilityMonths", headerName: "Eligibility (months)", flex: 0.75, minWidth: 110 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    }
                ]
            });
        }

        // =====================================================
        // 8.2 Employee Welfare Request
        // =====================================================
        function initEmployeeWelfareRequest() {
            initCrud({
                gridId: "EmployeeWelfareRequestGrid",
                gridTitle: "Employee Welfare Request",
                buttonLabel: "New request",
                buttonTitle: "Record a welfare assistance request",
                modalSel: "#welfareRequestModal",
                formSelector: "#welfareRequestForm",
                idSelector: "#welfareRequestId",
                titleSel: "#welfareRequestModalTitle",
                titleNew: "New welfare request",
                titleEdit: "Edit welfare request",
                saveSel: "#welfareRequestSave",
                saveNew: "Create request",
                saveEdit: "Save changes",
                loadError: "Failed to load welfare requests.",
                filterForm: "#welfareRequestFilterForm",
                filterReset: "#welfareRequestReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["year", "#welfareRequestFilterYear"],
                        ["branchId", "#welfareRequestFilterBranch"],
                        ["employeeId", "#welfareRequestFilterEmployee"],
                        ["fundId", "#welfareRequestFilterFund"],
                        ["status", "#welfareRequestFilterStatus"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#welfareRequestFilterYear", yearItems(lookups), "All years");
                    fill("#welfareRequestFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#welfareRequestFilterEmployee", employeeItems(lookups), "All employees");
                    fill("#welfareRequestFilterFund", optionItems(lookups.welfareFunds), "All welfare funds");
                    fill("#welfareRequestEmployee", employeeItems(lookups), "Select employee");
                    fill("#welfareRequestBranch", optionItems(lookups.branches), "Employee default company");
                    fill("#welfareRequestFund", optionItems(lookups.welfareFunds), "Select welfare fund");
                },
                fillDefaults: function () {
                    setVal("#welfareRequestRequestNo", "");
                    setSelect("#welfareRequestEmployee", "");
                    setSelect("#welfareRequestBranch", "");
                    setSelect("#welfareRequestFund", "");
                    setVal("#welfareRequestAssistanceType", "Medical Assistance");
                    setVal("#welfareRequestDate", App.localTodayIso());
                    setVal("#welfareRequestRequiredDate", "");
                    setVal("#welfareRequestAmount", "0");
                    setVal("#welfareRequestReason", "");
                    setVal("#welfareRequestRemarks", "");
                },
                fillForm: function (row) {
                    setVal("#welfareRequestRequestNo", row.requestNo || "");
                    setSelect("#welfareRequestEmployee", row.employeeId || "");
                    setSelect("#welfareRequestBranch", row.branchId || "");
                    setSelect("#welfareRequestFund", row.welfareFundSetupId || "");
                    setVal("#welfareRequestAssistanceType", row.assistanceType || "Medical Assistance");
                    setVal("#welfareRequestDate", App.dateOnly(row.requestDate) || App.localTodayIso());
                    setVal("#welfareRequestRequiredDate", row.requiredDate ? App.dateOnly(row.requiredDate) : "");
                    setVal("#welfareRequestAmount", row.requestedAmount || 0);
                    setVal("#welfareRequestReason", row.reason || "");
                    setVal("#welfareRequestRemarks", row.remarks || "");
                },
                buildPayload: function () {
                    return {
                        RequestNo: v("#welfareRequestRequestNo") || null,
                        EmployeeId: v("#welfareRequestEmployee"),
                        BranchId: v("#welfareRequestBranch") || null,
                        WelfareFundSetupId: v("#welfareRequestFund") || null,
                        AssistanceType: v("#welfareRequestAssistanceType"),
                        RequestDate: v("#welfareRequestDate"),
                        RequiredDate: v("#welfareRequestRequiredDate") || null,
                        RequestedAmount: numVal("#welfareRequestAmount"),
                        Reason: v("#welfareRequestReason"),
                        Remarks: v("#welfareRequestRemarks") || null
                    };
                },
                delete: {
                    modalSel: "#deleteWelfareRequestModal",
                    nameSel: "#deleteWelfareRequestName",
                    errorSel: "#deleteWelfareRequestError",
                    confirmSel: "#confirmDeleteWelfareRequest",
                    nameGetter: function (row) { return row.requestNo || "welfare request"; }
                },
                columns: [
                    {
                        field: "requestNo", headerName: "Request", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.requestNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.requestDate ? App.formatDate(p.data.requestDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    {
                        field: "fundName", headerName: "Welfare fund", flex: 1.15, minWidth: 150,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return esc(p.data.fundName || "-") +
                                '<div class="muted">' + esc(p.data.assistanceType || "") + "</div>";
                        }
                    },
                    moneyColumn("requestedAmount", "Requested"),
                    moneyColumn("approvedAmount", "Approved"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success" }),
                    dateColumn("requiredDate", "Required date")
                ]
            });
        }

        // =====================================================
        // 8.3 Welfare Assistance Approval
        // =====================================================
        function initWelfareAssistanceApproval() {
            const gridElement = byId("WelfareAssistanceApprovalGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canUpdate = cfg.canUpdate === "true";
            let gridRef = null;
            let pendingDecision = null;
            let pendingDisbursement = null;

            function openDecision(row, mode) {
                pendingDecision = { row: row, mode: mode };
                const approve = mode === "approve";
                $("#welfareDecisionTitle").text(approve ? "Approve welfare request" : "Reject welfare request");
                $("#welfareDecisionConfirm").text(approve ? "Approve request" : "Reject request")
                    .toggleClass("btn-danger", !approve).toggleClass("btn-primary", approve);
                $("#welfareDecisionAmountWrap").toggle(approve);
                setVal("#welfareDecisionApprovedAmount", approve ? (row.approvedAmount || row.requestedAmount || 0) : 0);
                setVal("#welfareDecisionRemarks", "");
                $("#welfareDecisionSummary").html(
                    "<strong>" + esc(row.requestNo || "request") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Type: " + esc(row.assistanceType || "") + " | Requested: " + esc(App.formatAmount(row.requestedAmount)) +
                    "<br />Reason: " + esc(row.reason || "-"));
                App.clearFormErrors("#welfareDecisionForm");
                App.openModal($("#welfareDecisionModal"));
            }

            $("#welfareDecisionForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingDecision) { return; }
                const target = pendingDecision;
                const url = App.makeUrl(target.mode === "approve" ? cfg.approveUrl : cfg.rejectUrl, target.row.id);
                postForm(url, {
                    ApprovedAmount: target.mode === "approve" ? numVal("#welfareDecisionApprovedAmount") : 0,
                    Remarks: v("#welfareDecisionRemarks")
                }, "#welfareDecisionForm", "#welfareDecisionConfirm", function (response) {
                    App.closeModal($("#welfareDecisionModal"));
                    pendingDecision = null;
                    toast("success", response.message || "Welfare request decision saved.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            function openDisbursement(row) {
                pendingDisbursement = row;
                setVal("#welfareDisbursementMethod", "Bank Transfer");
                setVal("#welfareDisbursementReference", "");
                setVal("#welfareDisbursementRemarks", "");
                $("#welfareDisbursementSummary").html(
                    "<strong>" + esc(row.requestNo || "request") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Approved amount: " + esc(App.formatAmount(row.approvedAmount || 0)));
                App.clearFormErrors("#welfareDisbursementForm");
                App.openModal($("#welfareDisbursementModal"));
            }

            $("#welfareDisbursementForm").on("submit", function (event) {
                event.preventDefault();
                if (!pendingDisbursement) { return; }
                const target = pendingDisbursement;
                postForm(App.makeUrl(cfg.disburseUrl, target.id), {
                    PaymentMethod: v("#welfareDisbursementMethod"),
                    ReferenceNo: v("#welfareDisbursementReference"),
                    Remarks: v("#welfareDisbursementRemarks")
                }, "#welfareDisbursementForm", "#welfareDisbursementConfirm", function (response) {
                    App.closeModal($("#welfareDisbursementModal"));
                    pendingDisbursement = null;
                    toast("success", response.message || "Welfare assistance disbursed.");
                    if (gridRef) { gridRef.refresh(); }
                });
            });

            const page = initCrud({
                gridId: "WelfareAssistanceApprovalGrid",
                gridTitle: "Welfare Assistance Approval",
                enableCreate: false,
                enableEdit: false,
                enableDelete: false,
                filterForm: "#welfareApprovalFilterForm",
                filterReset: "#welfareApprovalReset",
                filterParams: function () {
                    return searchFilterParams([
                        ["year", "#welfareApprovalFilterYear"],
                        ["branchId", "#welfareApprovalFilterBranch"],
                        ["employeeId", "#welfareApprovalFilterEmployee"],
                        ["fundId", "#welfareApprovalFilterFund"],
                        ["status", "#welfareApprovalFilterStatus"]
                    ]);
                },
                applyLookups: function (lookups) {
                    if (!lookups) { return; }
                    fill("#welfareApprovalFilterYear", yearItems(lookups), "All years");
                    fill("#welfareApprovalFilterBranch", optionItems(lookups.branches), "All companies");
                    fill("#welfareApprovalFilterEmployee", employeeItems(lookups), "All employees");
                    fill("#welfareApprovalFilterFund", optionItems(lookups.welfareFunds), "All welfare funds");
                },
                columns: [
                    {
                        field: "requestNo", headerName: "Request", flex: 1.05, minWidth: 145,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.requestNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.requestDate ? App.formatDate(p.data.requestDate) : "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    {
                        field: "fundName", headerName: "Welfare fund", flex: 1.15, minWidth: 150,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return esc(p.data.fundName || "-") +
                                '<div class="muted">' + esc(p.data.assistanceType || "") + "</div>";
                        }
                    },
                    moneyColumn("requestedAmount", "Requested"),
                    moneyColumn("approvedAmount", "Approved"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success" }),
                    {
                        headerName: "Actions", flex: 0.7, minWidth: 95,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const row = p.data;
                            if (!canUpdate) { return '<span class="muted">-</span>'; }
                            const list = [];
                            if (row.status === "Pending") {
                                list.push(actionButton("icon-btn-view", "Approve welfare request", '<i class="fa-solid fa-check" aria-hidden="true"></i>', function () { openDecision(row, "approve"); }));
                                list.push(actionButton("icon-btn-delete", "Reject welfare request", '<i class="fa-solid fa-xmark" aria-hidden="true"></i>', function () { openDecision(row, "reject"); }));
                            }
                            if (row.status === "Approved") {
                                list.push(actionButton("icon-btn-view", "Disburse welfare assistance", '<i class="fa-solid fa-money-bill-wave" aria-hidden="true"></i>', function () { openDisbursement(row); }));
                            }
                            return list.length ? actionsWrap(list) : '<span class="muted">-</span>';
                        }
                    }
                ]
            });
            if (page) { gridRef = page.grid(); }
        }

        const pages = {
            "insurance-policy-setup": initInsurancePolicySetup,
            "employee-insurance-enrollment": initEmployeeInsuranceEnrollment,
            "insurance-claim": initInsuranceClaim,
            "medical-benefit-setup": initMedicalBenefitSetup,
            "medical-claim-entry": initMedicalClaimEntry,
            "medical-claim-approval": initMedicalClaimApproval,
            "welfare-fund-setup": initWelfareFundSetup,
            "employee-welfare-request": initEmployeeWelfareRequest,
            "welfare-assistance-approval": initWelfareAssistanceApproval
        };

        const init = pages[root.dataset.bwPage];
        if (init) { init(); }
    });
})(window.jQuery);
