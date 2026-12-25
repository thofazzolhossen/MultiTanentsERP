/* =========================================================
 * HRM Employee Benefits & Welfare
 * Shared grid, CRUD and workflow logic for pages 1.1 - 5.4.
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

        function monthLabel(month) { return MONTHS[(Number(month) || 0) - 1] || String(month || ""); }

        function fill(selector, items, placeholder) {
            App.fillSelect($(selector), items, placeholder);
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
                $(formSelector).find("select").each(function () { setSelect("#" + this.id, ""); });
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

        function setupDelete(grid, opts) {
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

        function setupActionModal(grid, opts) {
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

        // ---------- shared column builders ----------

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
                    const value = p.data[field];
                    return App.labelBadge(value, tones || {}, "muted");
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

        // =====================================================
        // 1.1 Employee Benefit Assignment
        // =====================================================
        function initBenefitAssignment() {
            const gridElement = byId("BenefitAssignmentGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#benefitAssignmentForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#benefitAssignmentFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#benefitAssignmentEmployee", employeeItems(lookups), "Select employee");
                fill("#benefitAssignmentBranch", optionItems(lookups.branches), "Employee default company");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("benefitAssignmentForm").reset();
                setVal("#benefitAssignmentId", "");
                if (data) {
                    setVal("#benefitAssignmentId", data.id);
                    setSelect("#benefitAssignmentEmployee", data.employeeId);
                    setSelect("#benefitAssignmentBranch", data.branchId || "");
                    setVal("#benefitAssignmentName", data.benefitName || "");
                    setVal("#benefitAssignmentCode", data.benefitCode || "");
                    setVal("#benefitAssignmentType", data.benefitType || "Health Insurance");
                    setVal("#benefitAssignmentEnrollmentDate", App.dateOnly(data.enrollmentDate) || App.localTodayIso());
                    setVal("#benefitAssignmentEffectiveFrom", App.dateOnly(data.effectiveFrom) || App.localTodayIso());
                    setVal("#benefitAssignmentEffectiveTo", App.dateOnly(data.effectiveTo) || "");
                    setVal("#benefitAssignmentEmployerContribution", data.employerContribution || 0);
                    setVal("#benefitAssignmentEmployeeContribution", data.employeeContribution || 0);
                    setVal("#benefitAssignmentCoverageAmount", data.coverageAmount || 0);
                    setVal("#benefitAssignmentStatus", data.status || "Active");
                    setVal("#benefitAssignmentRemarks", data.remarks || "");
                } else {
                    setVal("#benefitAssignmentType", "Health Insurance");
                    setVal("#benefitAssignmentEnrollmentDate", App.localTodayIso());
                    setVal("#benefitAssignmentEffectiveFrom", App.localTodayIso());
                    setVal("#benefitAssignmentEmployerContribution", "0");
                    setVal("#benefitAssignmentEmployeeContribution", "0");
                    setVal("#benefitAssignmentCoverageAmount", "0");
                    setVal("#benefitAssignmentStatus", "Active");
                }
                App.clearFormErrors(formSelector);
                $("#benefitAssignmentModalTitle").text(data ? "Edit employee benefit" : "Assign employee benefit");
                $("#benefitAssignmentSave").text(data ? "Save changes" : "Assign benefit");
                App.openModal($("#benefitAssignmentModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteBenefitAssignmentModal",
                nameSel: "#deleteBenefitAssignmentName",
                errorSel: "#deleteBenefitAssignmentError",
                confirmSel: "#confirmDeleteBenefitAssignment",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.benefitName || "benefit"; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#benefitAssignmentId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        EmployeeId: v("#benefitAssignmentEmployee"),
                        BranchId: v("#benefitAssignmentBranch") || null,
                        BenefitName: v("#benefitAssignmentName"),
                        BenefitCode: v("#benefitAssignmentCode"),
                        BenefitType: v("#benefitAssignmentType"),
                        EnrollmentDate: v("#benefitAssignmentEnrollmentDate"),
                        EffectiveFrom: v("#benefitAssignmentEffectiveFrom"),
                        EffectiveTo: v("#benefitAssignmentEffectiveTo") || null,
                        EmployerContribution: numVal("#benefitAssignmentEmployerContribution"),
                        EmployeeContribution: numVal("#benefitAssignmentEmployeeContribution"),
                        CoverageAmount: numVal("#benefitAssignmentCoverageAmount"),
                        Status: v("#benefitAssignmentStatus"),
                        Remarks: v("#benefitAssignmentRemarks")
                    },
                    formSelector,
                    "#benefitAssignmentSave",
                    function (response) {
                        App.closeModal($("#benefitAssignmentModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>Assign benefit</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Assign a benefit to an employee",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("BenefitAssignmentGrid", {
                title: "Employee Benefit Assignments",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load benefit assignments."); });
                },
                buttons: buttons,
                columnDefs: [
                    employeeColumn("Employee"),
                    {
                        field: "benefitName", headerName: "Benefit", flex: 1.3, minWidth: 170,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.benefitName || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.benefitCode || "") + "</div>";
                        }
                    },
                    { field: "benefitType", headerName: "Type", flex: 0.95, minWidth: 120 },
                    dateColumn("effectiveFrom", "Effective from"),
                    moneyColumn("employerContribution", "Employer"),
                    moneyColumn("employeeContribution", "Employee"),
                    statusColumn("status", "Status", { Active: "success", Inactive: "muted", Expired: "danger" }),
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.benefitName || "benefit"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["branchId", "#benefitAssignmentFilterBranch"],
                    ["benefitType", "#benefitAssignmentFilterType"],
                    ["status", "#benefitAssignmentFilterStatus"],
                    ["search", "#benefitAssignmentFilterSearch"]
                ]);
            }

            bindFilters("#benefitAssignmentFilterForm", "#benefitAssignmentReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 1.2 Employee Benefit Register (read-only)
        // =====================================================
        function initBenefitRegister() {
            const gridElement = byId("BenefitRegisterGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const loadLookups = createLookups(gridElement);
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#benefitRegisterFilterBranch", optionItems(lookups.branches), "All companies");
            }

            function filterParams() {
                return searchFilterParams([
                    ["branchId", "#benefitRegisterFilterBranch"],
                    ["benefitType", "#benefitRegisterFilterType"],
                    ["status", "#benefitRegisterFilterStatus"],
                    ["search", "#benefitRegisterFilterSearch"]
                ]);
            }

            grid = window.initGrid("BenefitRegisterGrid", {
                title: "Employee Benefit Register",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load the benefit register."); });
                },
                columnDefs: [
                    employeeColumn("Employee"),
                    { field: "benefitName", headerName: "Benefit", flex: 1.4, minWidth: 170 },
                    { field: "benefitCode", headerName: "Code", flex: 0.7, minWidth: 95 },
                    { field: "benefitType", headerName: "Type", flex: 0.95, minWidth: 120 },
                    dateColumn("enrollmentDate", "Enrolled"),
                    dateColumn("effectiveFrom", "Effective from"),
                    dateColumn("effectiveTo", "Effective to"),
                    moneyColumn("employerContribution", "Employer"),
                    moneyColumn("employeeContribution", "Employee"),
                    moneyColumn("coverageAmount", "Coverage"),
                    statusColumn("status", "Status", { Active: "success", Inactive: "muted", Expired: "danger" })
                ]
            });

            bindFilters("#benefitRegisterFilterForm", "#benefitRegisterReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 2.1 Bonus Setup
        // =====================================================
        function initBonusSetup() {
            const gridElement = byId("BonusSetupGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const formSelector = "#bonusSetupForm";
            let grid = null;

            function openForm(data) {
                document.getElementById("bonusSetupForm").reset();
                setVal("#bonusSetupId", "");
                if (data) {
                    setVal("#bonusSetupId", data.id);
                    setVal("#bonusSetupName", data.name || "");
                    setVal("#bonusSetupCode", data.code || "");
                    setVal("#bonusSetupType", data.bonusType || "Festival Bonus");
                    setVal("#bonusSetupCalculationType", data.calculationType || "Fixed");
                    setVal("#bonusSetupAmount", data.amount || 0);
                    setVal("#bonusSetupPercentage", data.percentage || 0);
                    setVal("#bonusSetupPercentageBase", data.percentageBase || "Basic Salary");
                    setVal("#bonusSetupEligibilityMonths", data.eligibilityMonths || 0);
                    setVal("#bonusSetupEffectiveFrom", App.dateOnly(data.effectiveFrom) || App.localTodayIso());
                    setVal("#bonusSetupIsTaxable", Boolean(data.isTaxable));
                    setVal("#bonusSetupIsActive", Boolean(data.isActive));
                    setVal("#bonusSetupDescription", data.description || "");
                } else {
                    setVal("#bonusSetupType", "Festival Bonus");
                    setVal("#bonusSetupCalculationType", "Fixed");
                    setVal("#bonusSetupAmount", "0");
                    setVal("#bonusSetupPercentage", "0");
                    setVal("#bonusSetupPercentageBase", "Basic Salary");
                    setVal("#bonusSetupEligibilityMonths", "0");
                    setVal("#bonusSetupEffectiveFrom", App.localTodayIso());
                    $("#bonusSetupIsTaxable").prop("checked", true);
                    $("#bonusSetupIsActive").prop("checked", true);
                }
                App.clearFormErrors(formSelector);
                $("#bonusSetupModalTitle").text(data ? "Edit bonus setup" : "New bonus setup");
                $("#bonusSetupSave").text(data ? "Save changes" : "Create setup");
                App.openModal($("#bonusSetupModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteBonusSetupModal",
                nameSel: "#deleteBonusSetupName",
                errorSel: "#deleteBonusSetupError",
                confirmSel: "#confirmDeleteBonusSetup",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.name || "bonus setup"; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#bonusSetupId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        Name: v("#bonusSetupName"),
                        Code: v("#bonusSetupCode"),
                        BonusType: v("#bonusSetupType"),
                        CalculationType: v("#bonusSetupCalculationType"),
                        Amount: numVal("#bonusSetupAmount"),
                        Percentage: numVal("#bonusSetupPercentage"),
                        PercentageBase: v("#bonusSetupPercentageBase"),
                        EligibilityMonths: numVal("#bonusSetupEligibilityMonths"),
                        IsTaxable: $("#bonusSetupIsTaxable").is(":checked"),
                        EffectiveFrom: v("#bonusSetupEffectiveFrom"),
                        IsActive: $("#bonusSetupIsActive").is(":checked"),
                        Description: v("#bonusSetupDescription")
                    },
                    formSelector,
                    "#bonusSetupSave",
                    function (response) {
                        App.closeModal($("#bonusSetupModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New setup</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a bonus setup",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("BonusSetupGrid", {
                title: "Bonus Setup",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET" })
                        .fail(function () { toast("error", "Failed to load bonus setups."); });
                },
                buttons: buttons,
                columnDefs: [
                    {
                        field: "name", headerName: "Bonus setup", flex: 1.4, minWidth: 180,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + "</div>";
                        }
                    },
                    { field: "bonusType", headerName: "Type", flex: 0.95, minWidth: 120 },
                    {
                        headerName: "Value", flex: 1, minWidth: 140,
                        valueGetter: function (p) {
                            if (!p.data) { return ""; }
                            return p.data.calculationType === "Percentage"
                                ? App.formatQty(p.data.percentage) + "% of " + (p.data.percentageBase || "Basic Salary")
                                : App.formatAmount(p.data.amount);
                        }
                    },
                    { field: "eligibilityMonths", headerName: "Eligibility (months)", flex: 0.8, minWidth: 120 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isTaxable", headerName: "Taxable", flex: 0.55, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.labelBadge(p.data.isTaxable ? "Yes" : "No", { Yes: "info", No: "muted" }) : ""; }
                    },
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.name || "bonus setup"; }
                    })
                ]
            });
        }

        // =====================================================
        // 2.2 Festival Bonus
        // =====================================================
        function initFestivalBonus() {
            const gridElement = byId("FestivalBonusGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#festivalBonusForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#festivalBonusFilterYear", yearItems(lookups), "All years");
                fill("#festivalBonusFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#festivalBonusFilterEmployee", employeeItems(lookups), "All employees");
                fill("#festivalBonusEmployee", employeeItems(lookups), "Select employee");
                fill("#festivalBonusBranch", optionItems(lookups.branches), "Employee default company");
                fill("#festivalBonusSetup", optionItems(lookups.bonusSetups), "No bonus setup");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("festivalBonusForm").reset();
                setVal("#festivalBonusId", "");
                const currentYear = String(new Date().getFullYear());
                if (data) {
                    setVal("#festivalBonusId", data.id);
                    setSelect("#festivalBonusEmployee", data.employeeId);
                    setSelect("#festivalBonusBranch", data.branchId || "");
                    setSelect("#festivalBonusSetup", data.bonusSetupId || "");
                    setVal("#festivalBonusFestivalName", data.festivalName || "");
                    setVal("#festivalBonusYear", data.bonusYear || currentYear);
                    setVal("#festivalBonusBasicSalary", data.basicSalary || 0);
                    setVal("#festivalBonusAmount", data.bonusAmount || 0);
                    setVal("#festivalBonusRemarks", data.remarks || "");
                } else {
                    setVal("#festivalBonusYear", currentYear);
                    setVal("#festivalBonusBasicSalary", "0");
                    setVal("#festivalBonusAmount", "0");
                }
                App.clearFormErrors(formSelector);
                $("#festivalBonusModalTitle").text(data ? "Edit festival bonus" : "New festival bonus");
                $("#festivalBonusSave").text(data ? "Save changes" : "Create entry");
                App.openModal($("#festivalBonusModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteFestivalBonusModal",
                nameSel: "#deleteFestivalBonusName",
                errorSel: "#deleteFestivalBonusError",
                confirmSel: "#confirmDeleteFestivalBonus",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return (row.festivalName || "festival bonus") + " - " + (row.employeeName || ""); }
            });

            const askAction = setupActionModal(function () { return grid; }, {
                modalSel: "#festivalBonusActionModal",
                titleSel: "#festivalBonusActionTitle",
                messageSel: "#festivalBonusActionMessage",
                errorSel: "#festivalBonusActionError",
                confirmSel: "#festivalBonusActionConfirm",
                title: function (row, mode) { return mode === "approve" ? "Approve festival bonus" : "Mark festival bonus paid"; },
                confirmText: function (row, mode) { return mode === "approve" ? "Approve" : "Mark paid"; },
                message: function (row, mode) {
                    return (mode === "approve" ? "Approve" : "Mark as paid") +
                        " festival bonus of <strong>" + esc(App.formatAmount(row.bonusAmount)) +
                        "</strong> for <strong>" + esc(row.employeeName || "") + "</strong> (" + esc(row.festivalName || "") + ") ?";
                },
                url: function (row, mode) {
                    return (mode === "approve" ? cfg.approveUrl : cfg.paidUrl) + "?id=" + encodeURIComponent(row.id);
                }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#festivalBonusId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        EmployeeId: v("#festivalBonusEmployee"),
                        BranchId: v("#festivalBonusBranch") || null,
                        BonusSetupId: v("#festivalBonusSetup") || null,
                        FestivalName: v("#festivalBonusFestivalName"),
                        BonusYear: numVal("#festivalBonusYear"),
                        BasicSalary: numVal("#festivalBonusBasicSalary"),
                        BonusAmount: numVal("#festivalBonusAmount"),
                        Remarks: v("#festivalBonusRemarks")
                    },
                    formSelector,
                    "#festivalBonusSave",
                    function (response) {
                        App.closeModal($("#festivalBonusModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New festival bonus</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a festival bonus entry",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("FestivalBonusGrid", {
                title: "Festival Bonus",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load festival bonus entries."); });
                },
                buttons: buttons,
                columnDefs: [
                    employeeColumn("Employee"),
                    {
                        field: "festivalName", headerName: "Festival", flex: 1.1, minWidth: 140,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.festivalName || "") + "</strong>" +
                                '<div class="muted">' + esc(String(p.data.bonusYear || "")) + (p.data.bonusSetupName ? " - " + esc(p.data.bonusSetupName) : "") + "</div>";
                        }
                    },
                    moneyColumn("basicSalary", "Basic salary"),
                    moneyColumn("bonusAmount", "Bonus"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Paid: "success", Rejected: "danger" }),
                    dateColumn("paymentDate", "Paid on"),
                    {
                        headerName: "Workflow", flex: 0.65, minWidth: 90,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const data = p.data;
                            if (!canUpdate) { return '<span class="muted">-</span>'; }
                            const list = [];
                            if (data.status === "Pending") {
                                list.push(actionButton("icon-btn-view", "Approve festival bonus " + (data.employeeName || ""),
                                    '<i class="fa-solid fa-check" aria-hidden="true"></i>',
                                    function () { askAction(data, "approve"); }));
                            }
                            if (data.status === "Approved") {
                                list.push(actionButton("icon-btn-view", "Mark festival bonus paid " + (data.employeeName || ""),
                                    '<i class="fa-solid fa-money-bill-wave" aria-hidden="true"></i>',
                                    function () { askAction(data, "paid"); }));
                            }
                            return list.length ? actionsWrap(list) : '<span class="muted">-</span>';
                        }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.festivalName || "festival bonus"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["bonusYear", "#festivalBonusFilterYear"],
                    ["branchId", "#festivalBonusFilterBranch"],
                    ["employeeId", "#festivalBonusFilterEmployee"],
                    ["status", "#festivalBonusFilterStatus"]
                ]);
            }

            bindFilters("#festivalBonusFilterForm", "#festivalBonusReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 3.1 Provident Fund Setup
        // =====================================================
        function initPfSetup() {
            const gridElement = byId("ProvidentFundSetupGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const formSelector = "#pfSetupForm";
            let grid = null;

            function openForm(data) {
                document.getElementById("pfSetupForm").reset();
                setVal("#pfSetupId", "");
                if (data) {
                    setVal("#pfSetupId", data.id);
                    setVal("#pfSetupName", data.name || "");
                    setVal("#pfSetupCode", data.code || "");
                    setVal("#pfSetupEmployeePercent", data.employeeContributionPercent);
                    setVal("#pfSetupEmployerPercent", data.employerContributionPercent);
                    setVal("#pfSetupContributionBase", data.contributionBase || "Basic Salary");
                    setVal("#pfSetupInterestRate", data.interestRatePercent || 0);
                    setVal("#pfSetupEligibilityMonths", data.eligibilityMonths || 0);
                    setVal("#pfSetupEffectiveFrom", App.dateOnly(data.effectiveFrom) || App.localTodayIso());
                    $("#pfSetupIsActive").prop("checked", Boolean(data.isActive));
                    setVal("#pfSetupDescription", data.description || "");
                } else {
                    setVal("#pfSetupEmployeePercent", "12");
                    setVal("#pfSetupEmployerPercent", "12");
                    setVal("#pfSetupContributionBase", "Basic Salary");
                    setVal("#pfSetupInterestRate", "0");
                    setVal("#pfSetupEligibilityMonths", "0");
                    setVal("#pfSetupEffectiveFrom", App.localTodayIso());
                    $("#pfSetupIsActive").prop("checked", true);
                }
                App.clearFormErrors(formSelector);
                $("#pfSetupModalTitle").text(data ? "Edit provident fund setup" : "New provident fund setup");
                $("#pfSetupSave").text(data ? "Save changes" : "Create setup");
                App.openModal($("#pfSetupModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deletePfSetupModal",
                nameSel: "#deletePfSetupName",
                errorSel: "#deletePfSetupError",
                confirmSel: "#confirmDeletePfSetup",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.name || "provident fund setup"; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#pfSetupId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        Name: v("#pfSetupName"),
                        Code: v("#pfSetupCode"),
                        EmployeeContributionPercent: numVal("#pfSetupEmployeePercent"),
                        EmployerContributionPercent: numVal("#pfSetupEmployerPercent"),
                        ContributionBase: v("#pfSetupContributionBase"),
                        InterestRatePercent: numVal("#pfSetupInterestRate"),
                        EligibilityMonths: numVal("#pfSetupEligibilityMonths"),
                        EffectiveFrom: v("#pfSetupEffectiveFrom"),
                        IsActive: $("#pfSetupIsActive").is(":checked"),
                        Description: v("#pfSetupDescription")
                    },
                    formSelector,
                    "#pfSetupSave",
                    function (response) {
                        App.closeModal($("#pfSetupModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New PF setup</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a provident fund setup",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("ProvidentFundSetupGrid", {
                title: "Provident Fund Setup",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET" })
                        .fail(function () { toast("error", "Failed to load provident fund setups."); });
                },
                buttons: buttons,
                columnDefs: [
                    {
                        field: "name", headerName: "PF setup", flex: 1.4, minWidth: 180,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + "</div>";
                        }
                    },
                    {
                        headerName: "Contribution %", flex: 0.95, minWidth: 140,
                        valueGetter: function (p) {
                            if (!p.data) { return ""; }
                            return "Employee " + App.formatQty(p.data.employeeContributionPercent) + "% / Employer " +
                                App.formatQty(p.data.employerContributionPercent) + "%";
                        }
                    },
                    { field: "contributionBase", headerName: "Base", flex: 0.75, minWidth: 110 },
                    {
                        field: "interestRatePercent", headerName: "Interest", flex: 0.65, minWidth: 95,
                        valueFormatter: function (p) { return App.formatQty(p.value) + "%"; }
                    },
                    { field: "eligibilityMonths", headerName: "Eligibility (months)", flex: 0.8, minWidth: 120 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.name || "provident fund setup"; }
                    })
                ]
            });
        }

        // =====================================================
        // 3.2 Employee PF Contribution
        // =====================================================
        function initPfContribution() {
            const gridElement = byId("EmployeePfContributionGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#pfContributionForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#pfContributionFilterYear", yearItems(lookups), "All years");
                fill("#pfContributionFilterMonth", monthItems(lookups), "All months");
                fill("#pfContributionFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#pfContributionFilterEmployee", employeeItems(lookups), "All employees");
                fill("#pfContributionEmployee", employeeItems(lookups), "Select employee");
                fill("#pfContributionBranch", optionItems(lookups.branches), "Employee default company");
                fill("#pfContributionSetup", optionItems(lookups.pfSetups), "Default rates (12% / 12%)");
                fill("#pfContributionPayYear", yearItems(lookups), "");
                fill("#pfContributionPayMonth", monthItems(lookups), "");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("pfContributionForm").reset();
                setVal("#pfContributionId", "");
                const now = new Date();
                if (data) {
                    setVal("#pfContributionId", data.id);
                    setSelect("#pfContributionEmployee", data.employeeId);
                    setSelect("#pfContributionBranch", data.branchId || "");
                    setSelect("#pfContributionSetup", data.providentFundSetupId || "");
                    setVal("#pfContributionPayYear", String(data.payYear));
                    setVal("#pfContributionPayMonth", String(data.payMonth));
                    setVal("#pfContributionBasicSalary", data.basicSalary || 0);
                    setVal("#pfContributionInterestAmount", data.interestAmount || 0);
                    setVal("#pfContributionStatus", data.status || "Posted");
                    setVal("#pfContributionRemarks", data.remarks || "");
                } else {
                    setVal("#pfContributionPayYear", String(now.getFullYear()));
                    setVal("#pfContributionPayMonth", String(now.getMonth() + 1));
                    setVal("#pfContributionBasicSalary", "0");
                    setVal("#pfContributionInterestAmount", "0");
                    setVal("#pfContributionStatus", "Posted");
                }
                App.clearFormErrors(formSelector);
                $("#pfContributionModalTitle").text(data ? "Edit PF contribution" : "New PF contribution");
                $("#pfContributionSave").text(data ? "Save changes" : "Record contribution");
                App.openModal($("#pfContributionModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deletePfContributionModal",
                nameSel: "#deletePfContributionName",
                errorSel: "#deletePfContributionError",
                confirmSel: "#confirmDeletePfContribution",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return (row.employeeName || "PF contribution") + " - " + monthLabel(row.payMonth) + " " + row.payYear; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#pfContributionId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        EmployeeId: v("#pfContributionEmployee"),
                        BranchId: v("#pfContributionBranch") || null,
                        ProvidentFundSetupId: v("#pfContributionSetup") || null,
                        PayYear: numVal("#pfContributionPayYear"),
                        PayMonth: numVal("#pfContributionPayMonth"),
                        BasicSalary: numVal("#pfContributionBasicSalary"),
                        InterestAmount: numVal("#pfContributionInterestAmount"),
                        Status: v("#pfContributionStatus"),
                        Remarks: v("#pfContributionRemarks")
                    },
                    formSelector,
                    "#pfContributionSave",
                    function (response) {
                        App.closeModal($("#pfContributionModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New contribution</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Record a PF contribution",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("EmployeePfContributionGrid", {
                title: "Employee PF Contributions",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load PF contributions."); });
                },
                buttons: buttons,
                columnDefs: [
                    employeeColumn("Employee"),
                    {
                        headerName: "Pay period", flex: 0.85, minWidth: 120,
                        valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                    },
                    { field: "providentFundSetupName", headerName: "PF setup", flex: 1, minWidth: 140, valueFormatter: function (p) { return p.value || "-"; } },
                    moneyColumn("basicSalary", "Basic salary"),
                    moneyColumn("employeeContribution", "Employee"),
                    moneyColumn("employerContribution", "Employer"),
                    moneyColumn("interestAmount", "Interest"),
                    moneyColumn("totalContribution", "Total"),
                    statusColumn("status", "Status", { Posted: "success", Draft: "muted" }),
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.employeeName || "PF contribution"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["payYear", "#pfContributionFilterYear"],
                    ["payMonth", "#pfContributionFilterMonth"],
                    ["branchId", "#pfContributionFilterBranch"],
                    ["employeeId", "#pfContributionFilterEmployee"],
                    ["status", "#pfContributionFilterStatus"]
                ]);
            }

            bindFilters("#pfContributionFilterForm", "#pfContributionReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 3.3 PF Statement (read-only)
        // =====================================================
        function initPfStatement() {
            const gridElement = byId("PfStatementGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const loadLookups = createLookups(gridElement);
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#pfStatementFilterYear", yearItems(lookups), "All years");
                fill("#pfStatementFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#pfStatementFilterEmployee", employeeItems(lookups), "All employees");
            }

            function filterParams() {
                return searchFilterParams([
                    ["payYear", "#pfStatementFilterYear"],
                    ["branchId", "#pfStatementFilterBranch"],
                    ["employeeId", "#pfStatementFilterEmployee"]
                ]);
            }

            grid = window.initGrid("PfStatementGrid", {
                title: "PF Statement",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load the PF statement."); });
                },
                columnDefs: [
                    employeeColumn("Employee"),
                    {
                        headerName: "Pay period", flex: 0.8, minWidth: 115,
                        valueGetter: function (p) { return p.data ? monthLabel(p.data.payMonth) + " " + p.data.payYear : ""; }
                    },
                    { field: "providentFundSetupName", headerName: "PF setup", flex: 1, minWidth: 140, valueFormatter: function (p) { return p.value || "-"; } },
                    moneyColumn("basicSalary", "Basic salary"),
                    moneyColumn("employeeContribution", "Employee"),
                    moneyColumn("employerContribution", "Employer"),
                    moneyColumn("interestAmount", "Interest"),
                    moneyColumn("totalContribution", "Total"),
                    statusColumn("status", "Status", { Posted: "success", Draft: "muted" })
                ]
            });

            bindFilters("#pfStatementFilterForm", "#pfStatementReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 4.1 Gratuity Policy Setup
        // =====================================================
        function initGratuityPolicy() {
            const gridElement = byId("GratuityPolicySetupGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const formSelector = "#gratuityPolicyForm";
            let grid = null;

            function openForm(data) {
                document.getElementById("gratuityPolicyForm").reset();
                setVal("#gratuityPolicyId", "");
                if (data) {
                    setVal("#gratuityPolicyId", data.id);
                    setVal("#gratuityPolicyName", data.name || "");
                    setVal("#gratuityPolicyCode", data.code || "");
                    setVal("#gratuityPolicyDays", data.gratuityDaysPerYear);
                    setVal("#gratuityPolicyWorkingDays", data.workingDaysPerMonth);
                    setVal("#gratuityPolicyEligibilityYears", data.eligibilityYears);
                    setVal("#gratuityPolicyMaxAmount", data.maximumAmount || 0);
                    setVal("#gratuityPolicyBase", data.calculationBase || "Last Drawn Salary");
                    setVal("#gratuityPolicyEffectiveFrom", App.dateOnly(data.effectiveFrom) || App.localTodayIso());
                    $("#gratuityPolicyIsActive").prop("checked", Boolean(data.isActive));
                    setVal("#gratuityPolicyDescription", data.description || "");
                } else {
                    setVal("#gratuityPolicyDays", "15");
                    setVal("#gratuityPolicyWorkingDays", "26");
                    setVal("#gratuityPolicyEligibilityYears", "5");
                    setVal("#gratuityPolicyMaxAmount", "0");
                    setVal("#gratuityPolicyBase", "Last Drawn Salary");
                    setVal("#gratuityPolicyEffectiveFrom", App.localTodayIso());
                    $("#gratuityPolicyIsActive").prop("checked", true);
                }
                App.clearFormErrors(formSelector);
                $("#gratuityPolicyModalTitle").text(data ? "Edit gratuity policy" : "New gratuity policy");
                $("#gratuityPolicySave").text(data ? "Save changes" : "Create policy");
                App.openModal($("#gratuityPolicyModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteGratuityPolicyModal",
                nameSel: "#deleteGratuityPolicyName",
                errorSel: "#deleteGratuityPolicyError",
                confirmSel: "#confirmDeleteGratuityPolicy",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.name || "gratuity policy"; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#gratuityPolicyId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        Name: v("#gratuityPolicyName"),
                        Code: v("#gratuityPolicyCode"),
                        GratuityDaysPerYear: numVal("#gratuityPolicyDays"),
                        WorkingDaysPerMonth: numVal("#gratuityPolicyWorkingDays"),
                        EligibilityYears: numVal("#gratuityPolicyEligibilityYears"),
                        MaximumAmount: numVal("#gratuityPolicyMaxAmount"),
                        CalculationBase: v("#gratuityPolicyBase"),
                        EffectiveFrom: v("#gratuityPolicyEffectiveFrom"),
                        IsActive: $("#gratuityPolicyIsActive").is(":checked"),
                        Description: v("#gratuityPolicyDescription")
                    },
                    formSelector,
                    "#gratuityPolicySave",
                    function (response) {
                        App.closeModal($("#gratuityPolicyModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New policy</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a gratuity policy",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("GratuityPolicySetupGrid", {
                title: "Gratuity Policy Setup",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET" })
                        .fail(function () { toast("error", "Failed to load gratuity policies."); });
                },
                buttons: buttons,
                columnDefs: [
                    {
                        field: "name", headerName: "Policy", flex: 1.4, minWidth: 180,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.name || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.code || "") + "</div>";
                        }
                    },
                    {
                        headerName: "Formula", flex: 1.1, minWidth: 150,
                        valueGetter: function (p) {
                            if (!p.data) { return ""; }
                            return App.formatQty(p.data.gratuityDaysPerYear) + " days/year / " +
                                App.formatQty(p.data.workingDaysPerMonth) + " working days";
                        }
                    },
                    {
                        headerName: "Eligibility", flex: 0.75, minWidth: 95,
                        valueGetter: function (p) { return p.data ? App.formatQty(p.data.eligibilityYears) + " years" : ""; }
                    },
                    moneyColumn("maximumAmount", "Max amount"),
                    { field: "calculationBase", headerName: "Base", flex: 0.95, minWidth: 130 },
                    dateColumn("effectiveFrom", "Effective from"),
                    {
                        field: "isActive", headerName: "Active", flex: 0.6, minWidth: 85,
                        cellRenderer: function (p) { return p.data ? App.statusBadge(p.data.isActive) : ""; }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.name || "gratuity policy"; }
                    })
                ]
            });
        }

        // =====================================================
        // 4.2 Gratuity Calculation
        // =====================================================
        function initGratuityCalculation() {
            const gridElement = byId("GratuityCalculationGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#gratuityCalculationForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#gratuityCalculationFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#gratuityCalculationFilterEmployee", employeeItems(lookups), "All employees");
                fill("#gratuityCalculationEmployee", employeeItems(lookups), "Select employee");
                fill("#gratuityCalculationBranch", optionItems(lookups.branches), "Employee default company");
                fill("#gratuityCalculationPolicy", optionItems(lookups.gratuityPolicies), "Select policy");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("gratuityCalculationForm").reset();
                setVal("#gratuityCalculationId", "");
                if (data) {
                    setVal("#gratuityCalculationId", data.id);
                    setSelect("#gratuityCalculationEmployee", data.employeeId);
                    setSelect("#gratuityCalculationBranch", data.branchId || "");
                    setSelect("#gratuityCalculationPolicy", data.gratuityPolicySetupId || "");
                    setVal("#gratuityCalculationJoinDate", App.dateOnly(data.joinDate) || "");
                    setVal("#gratuityCalculationDate", App.dateOnly(data.calculationDate) || App.localTodayIso());
                    setVal("#gratuityCalculationLastBasicSalary", data.lastBasicSalary || 0);
                    setVal("#gratuityCalculationRemarks", data.remarks || "");
                } else {
                    setVal("#gratuityCalculationJoinDate", "");
                    setVal("#gratuityCalculationDate", App.localTodayIso());
                    setVal("#gratuityCalculationLastBasicSalary", "0");
                }
                App.clearFormErrors(formSelector);
                $("#gratuityCalculationModalTitle").text(data ? "Edit gratuity calculation" : "New gratuity calculation");
                $("#gratuityCalculationSave").text(data ? "Save changes" : "Calculate gratuity");
                App.openModal($("#gratuityCalculationModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteGratuityCalculationModal",
                nameSel: "#deleteGratuityCalculationName",
                errorSel: "#deleteGratuityCalculationError",
                confirmSel: "#confirmDeleteGratuityCalculation",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.employeeName || "gratuity calculation"; }
            });

            const askApprove = setupActionModal(function () { return grid; }, {
                modalSel: "#gratuityCalculationActionModal",
                titleSel: "#gratuityCalculationActionTitle",
                messageSel: "#gratuityCalculationActionMessage",
                errorSel: "#gratuityCalculationActionError",
                confirmSel: "#gratuityCalculationActionConfirm",
                title: "Approve gratuity calculation",
                confirmText: "Approve",
                message: function (row) {
                    return "Approve gratuity amount <strong>" + esc(App.formatAmount(row.gratuityAmount)) +
                        "</strong> for <strong>" + esc(row.employeeName || "") + "</strong>?";
                },
                url: function (row) { return cfg.approveUrl + "?id=" + encodeURIComponent(row.id); }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#gratuityCalculationId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        EmployeeId: v("#gratuityCalculationEmployee"),
                        BranchId: v("#gratuityCalculationBranch") || null,
                        GratuityPolicySetupId: v("#gratuityCalculationPolicy") || null,
                        JoinDate: v("#gratuityCalculationJoinDate"),
                        CalculationDate: v("#gratuityCalculationDate"),
                        LastBasicSalary: numVal("#gratuityCalculationLastBasicSalary"),
                        Remarks: v("#gratuityCalculationRemarks")
                    },
                    formSelector,
                    "#gratuityCalculationSave",
                    function (response) {
                        App.closeModal($("#gratuityCalculationModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>Calculate gratuity</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Calculate gratuity for an employee",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("GratuityCalculationGrid", {
                title: "Gratuity Calculation",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load gratuity calculations."); });
                },
                buttons: buttons,
                columnDefs: [
                    employeeColumn("Employee"),
                    { field: "policyName", headerName: "Policy", flex: 1.1, minWidth: 150, valueFormatter: function (p) { return p.value || "-"; } },
                    dateColumn("joinDate", "Join date"),
                    dateColumn("calculationDate", "Calculated on"),
                    {
                        headerName: "Service", flex: 0.7, minWidth: 95,
                        valueGetter: function (p) { return p.data ? App.formatQty(p.data.yearsOfService) + " years" : ""; }
                    },
                    moneyColumn("lastBasicSalary", "Last basic"),
                    moneyColumn("gratuityAmount", "Gratuity"),
                    statusColumn("status", "Status", { Calculated: "warning", Approved: "success" }),
                    {
                        headerName: "Workflow", flex: 0.6, minWidth: 85,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const data = p.data;
                            if (!canUpdate || data.status !== "Calculated") { return '<span class="muted">-</span>'; }
                            return actionsWrap([
                                actionButton("icon-btn-view", "Approve gratuity calculation " + (data.employeeName || ""),
                                    '<i class="fa-solid fa-check" aria-hidden="true"></i>',
                                    function () { askApprove(data, "approve"); })
                            ]);
                        }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.employeeName || "gratuity calculation"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["branchId", "#gratuityCalculationFilterBranch"],
                    ["employeeId", "#gratuityCalculationFilterEmployee"],
                    ["status", "#gratuityCalculationFilterStatus"]
                ]);
            }

            bindFilters("#gratuityCalculationFilterForm", "#gratuityCalculationReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 4.3 Gratuity Settlement
        // =====================================================
        function initGratuitySettlement() {
            const gridElement = byId("GratuitySettlementGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#gratuitySettlementForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#gratuitySettlementFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#gratuitySettlementFilterEmployee", employeeItems(lookups), "All employees");
                fill("#gratuitySettlementEmployee", employeeItems(lookups), "Select employee");
                fill("#gratuitySettlementBranch", optionItems(lookups.branches), "Employee default company");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("gratuitySettlementForm").reset();
                setVal("#gratuitySettlementId", "");
                if (data) {
                    setVal("#gratuitySettlementId", data.id);
                    setSelect("#gratuitySettlementEmployee", data.employeeId);
                    setSelect("#gratuitySettlementBranch", data.branchId || "");
                    setVal("#gratuitySettlementDate", App.dateOnly(data.settlementDate) || App.localTodayIso());
                    setVal("#gratuitySettlementAmount", data.settledAmount || 0);
                    setVal("#gratuitySettlementPaymentMethod", data.paymentMethod || "Bank Transfer");
                    setVal("#gratuitySettlementReference", data.referenceNo || "");
                    setVal("#gratuitySettlementRemarks", data.remarks || "");
                } else {
                    setVal("#gratuitySettlementDate", App.localTodayIso());
                    setVal("#gratuitySettlementAmount", "0");
                    setVal("#gratuitySettlementPaymentMethod", "Bank Transfer");
                }
                App.clearFormErrors(formSelector);
                $("#gratuitySettlementModalTitle").text(data ? "Edit gratuity settlement" : "New gratuity settlement");
                $("#gratuitySettlementSave").text(data ? "Save changes" : "Create settlement");
                App.openModal($("#gratuitySettlementModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteGratuitySettlementModal",
                nameSel: "#deleteGratuitySettlementName",
                errorSel: "#deleteGratuitySettlementError",
                confirmSel: "#confirmDeleteGratuitySettlement",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.employeeName || "gratuity settlement"; }
            });

            const askSettle = setupActionModal(function () { return grid; }, {
                modalSel: "#gratuitySettlementActionModal",
                titleSel: "#gratuitySettlementActionTitle",
                messageSel: "#gratuitySettlementActionMessage",
                errorSel: "#gratuitySettlementActionError",
                confirmSel: "#gratuitySettlementActionConfirm",
                title: "Complete gratuity settlement",
                confirmText: "Mark settled",
                message: function (row) {
                    return "Mark gratuity settlement of <strong>" + esc(App.formatAmount(row.settledAmount)) +
                        "</strong> for <strong>" + esc(row.employeeName || "") + "</strong> as settled?";
                },
                url: function (row) { return cfg.settleUrl + "?id=" + encodeURIComponent(row.id); }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#gratuitySettlementId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        EmployeeId: v("#gratuitySettlementEmployee"),
                        BranchId: v("#gratuitySettlementBranch") || null,
                        GratuityCalculationId: null,
                        SettlementDate: v("#gratuitySettlementDate"),
                        SettledAmount: numVal("#gratuitySettlementAmount"),
                        PaymentMethod: v("#gratuitySettlementPaymentMethod"),
                        ReferenceNo: v("#gratuitySettlementReference"),
                        Remarks: v("#gratuitySettlementRemarks")
                    },
                    formSelector,
                    "#gratuitySettlementSave",
                    function (response) {
                        App.closeModal($("#gratuitySettlementModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New settlement</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a gratuity settlement",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("GratuitySettlementGrid", {
                title: "Gratuity Settlement",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load gratuity settlements."); });
                },
                buttons: buttons,
                columnDefs: [
                    employeeColumn("Employee"),
                    dateColumn("settlementDate", "Settlement date"),
                    moneyColumn("settledAmount", "Settled amount"),
                    { field: "paymentMethod", headerName: "Payment method", flex: 0.85, minWidth: 120 },
                    { field: "referenceNo", headerName: "Reference", flex: 0.9, minWidth: 120 },
                    statusColumn("status", "Status", { Pending: "warning", Settled: "success", Cancelled: "danger" }),
                    {
                        headerName: "Workflow", flex: 0.6, minWidth: 85,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const data = p.data;
                            if (!canUpdate || data.status !== "Pending") { return '<span class="muted">-</span>'; }
                            return actionsWrap([
                                actionButton("icon-btn-view", "Complete gratuity settlement " + (data.employeeName || ""),
                                    '<i class="fa-solid fa-check" aria-hidden="true"></i>',
                                    function () { askSettle(data, "settle"); })
                            ]);
                        }
                    },
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.employeeName || "gratuity settlement"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["status", "#gratuitySettlementFilterStatus"],
                    ["branchId", "#gratuitySettlementFilterBranch"],
                    ["employeeId", "#gratuitySettlementFilterEmployee"]
                ]);
            }

            bindFilters("#gratuitySettlementFilterForm", "#gratuitySettlementReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 5.1 Loan Application
        // =====================================================
        function initLoanApplication() {
            const gridElement = byId("LoanApplicationGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canUpdate = cfg.canUpdate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#loanApplicationForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#loanApplicationFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#loanApplicationEmployee", employeeItems(lookups), "Select employee");
                fill("#loanApplicationBranch", optionItems(lookups.branches), "Employee default company");
            }

            async function openForm(data) {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("loanApplicationForm").reset();
                setVal("#loanApplicationId", "");
                if (data) {
                    setVal("#loanApplicationId", data.id);
                    setSelect("#loanApplicationEmployee", data.employeeId);
                    setSelect("#loanApplicationBranch", data.branchId || "");
                    setVal("#loanApplicationLoanNo", data.loanNo || "");
                    setVal("#loanApplicationLoanType", data.loanType || "Personal");
                    setVal("#loanApplicationAmount", data.loanAmount || 0);
                    setVal("#loanApplicationInstallments", data.installmentCount || 12);
                    setVal("#loanApplicationInterest", data.interestRatePercent || 0);
                    setVal("#loanApplicationPurpose", data.purpose || "");
                    setVal("#loanApplicationDate", App.dateOnly(data.applicationDate) || App.localTodayIso());
                    setVal("#loanApplicationRemarks", data.remarks || "");
                } else {
                    setVal("#loanApplicationLoanType", "Personal");
                    setVal("#loanApplicationAmount", "0");
                    setVal("#loanApplicationInstallments", "12");
                    setVal("#loanApplicationInterest", "0");
                    setVal("#loanApplicationDate", App.localTodayIso());
                }
                App.clearFormErrors(formSelector);
                $("#loanApplicationModalTitle").text(data ? "Edit loan application" : "New loan application");
                $("#loanApplicationSave").text(data ? "Save changes" : "Create application");
                App.openModal($("#loanApplicationModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteLoanApplicationModal",
                nameSel: "#deleteLoanApplicationName",
                errorSel: "#deleteLoanApplicationError",
                confirmSel: "#confirmDeleteLoanApplication",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return row.loanNo || "loan application"; }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                const id = v("#loanApplicationId");
                postForm(
                    id ? App.makeUrl(cfg.updateUrl, id) : cfg.createUrl,
                    {
                        LoanNo: v("#loanApplicationLoanNo") || null,
                        EmployeeId: v("#loanApplicationEmployee"),
                        BranchId: v("#loanApplicationBranch") || null,
                        LoanType: v("#loanApplicationLoanType"),
                        LoanAmount: numVal("#loanApplicationAmount"),
                        InstallmentCount: numVal("#loanApplicationInstallments"),
                        InterestRatePercent: numVal("#loanApplicationInterest"),
                        Purpose: v("#loanApplicationPurpose"),
                        ApplicationDate: v("#loanApplicationDate"),
                        Remarks: v("#loanApplicationRemarks")
                    },
                    formSelector,
                    "#loanApplicationSave",
                    function (response) {
                        App.closeModal($("#loanApplicationModal"));
                        toast("success", response.message || "Saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>New loan application</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Create a loan application",
                    onClick: function () { openForm(null); }
                });
            }

            grid = window.initGrid("LoanApplicationGrid", {
                title: "Employee Loan Applications",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load loan applications."); });
                },
                buttons: buttons,
                columnDefs: [
                    {
                        field: "loanNo", headerName: "Loan", flex: 1.1, minWidth: 140,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.loanNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.loanType || "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    moneyColumn("loanAmount", "Loan amount"),
                    {
                        headerName: "Installment", flex: 0.9, minWidth: 125,
                        valueGetter: function (p) {
                            return p.data ? App.formatAmount(p.data.monthlyInstallment) + " x " + p.data.installmentCount : "";
                        }
                    },
                    {
                        field: "interestRatePercent", headerName: "Interest", flex: 0.65, minWidth: 90,
                        valueFormatter: function (p) { return App.formatQty(p.value) + "%"; }
                    },
                    dateColumn("applicationDate", "Applied on"),
                    statusColumn("status", "Status", { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success", Closed: "muted" }),
                    App.actionsColumn({
                        canUpdate: canUpdate, canDelete: canDelete,
                        onEdit: function (row) { openForm(row); },
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.loanNo || "loan application"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["status", "#loanApplicationFilterStatus"],
                    ["branchId", "#loanApplicationFilterBranch"],
                    ["loanType", "#loanApplicationFilterType"]
                ]);
            }

            bindFilters("#loanApplicationFilterForm", "#loanApplicationReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 5.2 Loan Approval
        // =====================================================
        function initLoanApproval() {
            const gridElement = byId("LoanApprovalGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canUpdate = cfg.canUpdate === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#loanDecisionForm";
            let grid = null;
            let pending = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#loanApprovalFilterBranch", optionItems(lookups.branches), "All companies");
            }

            function openDecision(row, mode) {
                pending = { row: row, mode: mode };
                const approve = mode === "approve";
                $("#loanDecisionTitle").text(approve ? "Approve loan application" : "Reject loan application");
                $("#loanDecisionConfirm").text(approve ? "Approve loan" : "Reject loan")
                    .toggleClass("btn-danger", !approve).toggleClass("btn-primary", approve);
                $("#loanDecisionSummary").html(
                    "<strong>" + esc(row.loanNo || "loan") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Type: " + esc(row.loanType || "") +
                    " | Amount: " + esc(App.formatAmount(row.loanAmount)) +
                    " | Monthly: " + esc(App.formatAmount(row.monthlyInstallment)) +
                    "<br />Purpose: " + esc(row.purpose || "-"));
                $("#loanDecisionRemarks").val("");
                App.clearFormErrors(formSelector);
                App.openModal($("#loanDecisionModal"));
            }

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                if (!pending) { return; }
                const target = pending;
                const url = (target.mode === "approve" ? cfg.approveUrl : cfg.rejectUrl) +
                    "?id=" + encodeURIComponent(target.row.id);
                postForm(
                    url,
                    { Remarks: v("#loanDecisionRemarks") },
                    formSelector,
                    "#loanDecisionConfirm",
                    function (response) {
                        App.closeModal($("#loanDecisionModal"));
                        pending = null;
                        toast("success", response.message || "Decision saved.");
                        if (grid) { grid.refresh(); }
                    });
            });

            grid = window.initGrid("LoanApprovalGrid", {
                title: "Loan Approval",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load loan applications."); });
                },
                columnDefs: [
                    {
                        field: "loanNo", headerName: "Loan", flex: 1.1, minWidth: 140,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.loanNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.loanType || "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    moneyColumn("loanAmount", "Loan amount"),
                    {
                        headerName: "Installment", flex: 0.9, minWidth: 125,
                        valueGetter: function (p) {
                            return p.data ? App.formatAmount(p.data.monthlyInstallment) + " x " + p.data.installmentCount : "";
                        }
                    },
                    {
                        field: "interestRatePercent", headerName: "Interest", flex: 0.65, minWidth: 90,
                        valueFormatter: function (p) { return App.formatQty(p.value) + "%"; }
                    },
                    dateColumn("applicationDate", "Applied on"),
                    {
                        field: "status", headerName: "Status", flex: 0.95, minWidth: 115,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const tones = { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success", Closed: "muted" };
                            const remarks = p.data.approvalRemarks
                                ? '<div class="muted">' + esc(p.data.approvalRemarks) + "</div>" : "";
                            return App.labelBadge(p.data.status, tones) + remarks;
                        }
                    },
                    {
                        headerName: "Actions", flex: 0.7, minWidth: 95,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const data = p.data;
                            if (!canUpdate || data.status !== "Pending") { return '<span class="muted">-</span>'; }
                            return actionsWrap([
                                actionButton("icon-btn-view", "Approve loan application " + (data.loanNo || ""),
                                    '<i class="fa-solid fa-check" aria-hidden="true"></i>',
                                    function () { openDecision(data, "approve"); }),
                                actionButton("icon-btn-delete", "Reject loan application " + (data.loanNo || ""),
                                    '<i class="fa-solid fa-xmark" aria-hidden="true"></i>',
                                    function () { openDecision(data, "reject"); })
                            ]);
                        }
                    }
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["status", "#loanApprovalFilterStatus"],
                    ["branchId", "#loanApprovalFilterBranch"]
                ]);
            }

            bindFilters("#loanApprovalFilterForm", "#loanApprovalReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 5.3 Loan Disbursement
        // =====================================================
        function initLoanDisbursement() {
            const gridElement = byId("LoanDisbursementGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canUpdate = cfg.canUpdate === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#loanDisbursementForm";
            let grid = null;
            let pending = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#loanDisbursementFilterBranch", optionItems(lookups.branches), "All companies");
            }

            function openDisburse(row) {
                pending = row;
                $("#loanDisbursementSummary").html(
                    "<strong>" + esc(row.loanNo || "loan") + "</strong> - " + esc(row.employeeName || "") +
                    "<br />Type: " + esc(row.loanType || "") +
                    " | Approved amount: " + esc(App.formatAmount(row.loanAmount)) +
                    " | Interest: " + esc(App.formatQty(row.interestRatePercent)) + "%" +
                    "<br />Payable: " + esc(App.formatAmount(row.loanAmount * (1 + (Number(row.interestRatePercent) || 0) / 100))) +
                    " | Monthly: " + esc(App.formatAmount(row.monthlyInstallment)));
                setVal("#loanDisbursementPaymentMethod", "Bank Transfer");
                setVal("#loanDisbursementReference", "");
                setVal("#loanDisbursementRemarks", "");
                App.clearFormErrors(formSelector);
                App.openModal($("#loanDisbursementModal"));
            }

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                if (!pending) { return; }
                const target = pending;
                postForm(
                    cfg.disburseUrl + "?id=" + encodeURIComponent(target.id),
                    {
                        PaymentMethod: v("#loanDisbursementPaymentMethod"),
                        ReferenceNo: v("#loanDisbursementReference"),
                        Remarks: v("#loanDisbursementRemarks")
                    },
                    formSelector,
                    "#loanDisbursementConfirm",
                    function (response) {
                        App.closeModal($("#loanDisbursementModal"));
                        pending = null;
                        toast("success", response.message || "Loan disbursed.");
                        if (grid) { grid.refresh(); }
                    });
            });

            grid = window.initGrid("LoanDisbursementGrid", {
                title: "Loan Disbursement",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load loan applications."); });
                },
                columnDefs: [
                    {
                        field: "loanNo", headerName: "Loan", flex: 1.1, minWidth: 140,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.loanNo || "") + "</strong>" +
                                '<div class="muted">' + esc(p.data.loanType || "") + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    moneyColumn("loanAmount", "Loan amount"),
                    moneyColumn("outstandingAmount", "Outstanding"),
                    dateColumn("applicationDate", "Applied on"),
                    dateColumn("disbursedAt", "Disbursed on"),
                    {
                        field: "status", headerName: "Status", flex: 0.9, minWidth: 110,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const tones = { Pending: "warning", Approved: "info", Rejected: "danger", Disbursed: "success", Closed: "muted" };
                            return App.labelBadge(p.data.status, tones);
                        }
                    },
                    {
                        headerName: "Actions", flex: 0.65, minWidth: 90,
                        filter: false, sortable: false, resizable: false,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            const data = p.data;
                            if (!canUpdate || data.status !== "Approved") { return '<span class="muted">-</span>'; }
                            return actionsWrap([
                                actionButton("icon-btn-view", "Disburse loan " + (data.loanNo || ""),
                                    '<i class="fa-solid fa-money-bill-transfer" aria-hidden="true"></i>',
                                    function () { openDisburse(data); })
                            ]);
                        }
                    }
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["status", "#loanDisbursementFilterStatus"],
                    ["branchId", "#loanDisbursementFilterBranch"]
                ]);
            }

            bindFilters("#loanDisbursementFilterForm", "#loanDisbursementReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        // =====================================================
        // 5.4 Loan Recovery
        // =====================================================
        function initLoanRecovery() {
            const gridElement = byId("LoanRecoveryGrid");
            if (!gridElement) { return; }
            const cfg = gridElement.dataset;
            const canCreate = cfg.canCreate === "true";
            const canDelete = cfg.canDelete === "true";
            const loadLookups = createLookups(gridElement);
            const formSelector = "#loanRecoveryForm";
            let grid = null;

            function applyLookups(lookups) {
                if (!lookups) { return; }
                fill("#loanRecoveryFilterBranch", optionItems(lookups.branches), "All companies");
                fill("#loanRecoveryFilterEmployee", employeeItems(lookups), "All employees");
                const allLoans = (lookups.loans || []).map(function (l) {
                    return { id: l.id, name: l.loanNo + " - " + l.employeeName + " (" + l.status + ")" };
                });
                fill("#loanRecoveryFilterLoan", allLoans, "All loans");
                const disbursed = (lookups.loans || []).filter(function (l) { return l.status === "Disbursed"; });
                fill("#loanRecoveryLoan", disbursed.map(function (l) {
                    return {
                        id: l.id,
                        name: l.loanNo + " - " + l.employeeName + " | Outstanding " + App.formatAmount(l.outstandingAmount)
                    };
                }), "Select disbursed loan");
            }

            async function openForm() {
                const lookups = await loadLookups();
                applyLookups(lookups);
                document.getElementById("loanRecoveryForm").reset();
                setVal("#loanRecoveryDate", App.localTodayIso());
                setVal("#loanRecoveryAmount", "0");
                setVal("#loanRecoveryMode", "Salary Deduction");
                App.clearFormErrors(formSelector);
                App.openModal($("#loanRecoveryModal"));
            }

            const askDelete = setupDelete(function () { return grid; }, {
                modalSel: "#deleteLoanRecoveryModal",
                nameSel: "#deleteLoanRecoveryName",
                errorSel: "#deleteLoanRecoveryError",
                confirmSel: "#confirmDeleteLoanRecovery",
                url: function (row) { return App.makeUrl(cfg.deleteUrl, row.id); },
                nameGetter: function (row) { return (row.loanNo || "loan recovery") + " #" + (row.installmentNo || ""); }
            });

            $(formSelector).on("submit", function (event) {
                event.preventDefault();
                postForm(
                    cfg.createUrl,
                    {
                        EmployeeLoanApplicationId: v("#loanRecoveryLoan"),
                        RecoveryDate: v("#loanRecoveryDate"),
                        Amount: numVal("#loanRecoveryAmount"),
                        Mode: v("#loanRecoveryMode"),
                        Remarks: v("#loanRecoveryRemarks")
                    },
                    formSelector,
                    "#loanRecoverySave",
                    function (response) {
                        App.closeModal($("#loanRecoveryModal"));
                        toast("success", response.message || "Recovery recorded.");
                        if (grid) { grid.refresh(); }
                    });
            });

            const buttons = [];
            if (canCreate) {
                buttons.push({
                    html: icons.add + "<span>Record recovery</span>",
                    className: "cg-btn cg-btn-primary",
                    title: "Record a loan recovery",
                    onClick: function () { openForm(); }
                });
            }

            grid = window.initGrid("LoanRecoveryGrid", {
                title: "Loan Recovery",
                rowData: function () {
                    return ajax({ url: cfg.listUrl, method: "GET", data: filterParams() })
                        .fail(function () { toast("error", "Failed to load loan recoveries."); });
                },
                buttons: buttons,
                columnDefs: [
                    {
                        field: "loanNo", headerName: "Loan", flex: 1.1, minWidth: 140,
                        cellRenderer: function (p) {
                            if (!p.data) { return ""; }
                            return "<strong>" + esc(p.data.loanNo || "") + "</strong>" +
                                '<div class="muted">Installment #' + esc(String(p.data.installmentNo || "")) + "</div>";
                        }
                    },
                    employeeColumn("Employee"),
                    dateColumn("recoveryDate", "Recovery date"),
                    moneyColumn("amount", "Amount"),
                    { field: "mode", headerName: "Mode", flex: 0.9, minWidth: 120 },
                    statusColumn("status", "Status", { Recovered: "success" }),
                    App.actionsColumn({
                        canUpdate: false, canDelete: canDelete,
                        onDelete: function (row) { askDelete(row); },
                        nameGetter: function (row) { return row.loanNo || "loan recovery"; }
                    })
                ]
            });

            function filterParams() {
                return searchFilterParams([
                    ["loanId", "#loanRecoveryFilterLoan"],
                    ["branchId", "#loanRecoveryFilterBranch"],
                    ["employeeId", "#loanRecoveryFilterEmployee"]
                ]);
            }

            bindFilters("#loanRecoveryFilterForm", "#loanRecoveryReset", function () { return grid; });
            loadLookups().then(applyLookups);
        }

        const pages = {
            "benefit-assignment": initBenefitAssignment,
            "benefit-register": initBenefitRegister,
            "bonus-setup": initBonusSetup,
            "festival-bonus": initFestivalBonus,
            "pf-setup": initPfSetup,
            "pf-contribution": initPfContribution,
            "pf-statement": initPfStatement,
            "gratuity-policy": initGratuityPolicy,
            "gratuity-calculation": initGratuityCalculation,
            "gratuity-settlement": initGratuitySettlement,
            "loan-application": initLoanApplication,
            "loan-approval": initLoanApproval,
            "loan-disbursement": initLoanDisbursement,
            "loan-recovery": initLoanRecovery
        };

        const init = pages[root.dataset.bwPage];
        if (init) { init(); }
    });
})(window.jQuery);
