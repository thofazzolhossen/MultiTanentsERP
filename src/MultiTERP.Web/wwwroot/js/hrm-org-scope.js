/* =========================================================
 * HRM organization scope (Branch / Department / Section)
 *
 * Every HRM entry modal shows the Branch, Department and Section
 * fields. The defaults come from the HRM global filter selections
 * when a single concrete value is chosen, otherwise from the saved
 * selection or the first available lookups. Selecting an employee
 * fills the fields from that employee's organization snapshot.
 *
 * The values are also appended to HRM create/update AJAX requests
 * so every HRM insert stores BranchId, DepartmentId and SectionId.
 * Employee-linked payloads fall back to the backend employee snapshot
 * unless the user explicitly changes the organization fields.
 * ========================================================= */
(function (window, document) {
    "use strict";

    const $ = window.jQuery;
    const root = document.body;

    if (!root || !$) {
        return;
    }

    const lookupUrl = root.getAttribute("data-hrm-org-lookups-url") || "";
    if (!lookupUrl) {
        return;
    }

    const STORAGE_KEY = "mt.hrm.orgScope";
    const EMPTY_GUID = "00000000000000000000000000000000";
    const ALL_VALUE = "__all__";
    const SCOPE_FIELDS = [
        { field: "BranchId", key: "branchId", kind: "branch" },
        { field: "DepartmentId", key: "departmentId", kind: "department" },
        { field: "SectionId", key: "sectionId", kind: "section" }
    ];
    const SKIPPED_MODALS = [
        "attendanceapprovalmodal",
        "attendancedevicelogprocessmodal",
        "claimdecisionmodal",
        "claimsettlementmodal",
        "leaveapprovalmodal",
        "leavedecisionmodal",
        "loandecisionmodal",
        "medicaldecisionmodal",
        "medicalpaymentmodal",
        "overtimeapprovalmodal",
        "payrolldecisionmodal",
        "payrollinputimportmodal",
        "payrolldisbursemodal",
        "payrollverifymodal",
        "unmatchedpunchassignmodal",
        "welfaredecisionmodal",
        "welfaredisbursementmodal",
        "branchmodal",
        "departmentmodal",
        "sectionmodal",
        "transfermodal"
    ];

    const lookups = {
        branches: [],
        departments: [],
        sections: [],
        employees: []
    };
    const employeesById = {};

    const state = {
        branchId: "",
        departmentId: "",
        sectionId: ""
    };

    function normalizeId(value) {
        if (value === null || value === undefined) {
            return "";
        }
        const text = String(value).trim();
        return text &&
            text.replace(/-/g, "").toLowerCase() !== EMPTY_GUID
            ? text
            : "";
    }

    function sameId(a, b) {
        return normalizeId(a).toLowerCase() === normalizeId(b).toLowerCase();
    }

    function isMeaningfulValue(value) {
        if (value === null || value === undefined) {
            return false;
        }
        if (typeof value === "string") {
            const text = value.trim();
            return text !== "" && text.replace(/-/g, "").toLowerCase() !== EMPTY_GUID;
        }
        if (Array.isArray(value)) {
            return value.length > 0;
        }
        return true;
    }

    function loadSavedState() {
        try {
            const raw = window.localStorage.getItem(STORAGE_KEY);
            if (!raw) {
                return {};
            }
            const saved = JSON.parse(raw);
            return saved && typeof saved === "object" ? saved : {};
        } catch (e) {
            return {};
        }
    }

    function persistState() {
        try {
            window.localStorage.setItem(STORAGE_KEY, JSON.stringify(state));
        } catch (e) {
            // Local storage can be unavailable; the in-memory selection still works.
        }
    }

    function pickItem(items, preferredId) {
        if (!items || items.length === 0) {
            return null;
        }
        if (isMeaningfulValue(preferredId)) {
            return items.find(function (item) {
                return sameId(item.id, preferredId);
            }) || null;
        }
        return null;
    }

    function sectionsForDepartment(departmentId) {
        if (!isMeaningfulValue(departmentId)) {
            return lookups.sections;
        }
        return lookups.sections.filter(function (section) {
            return !isMeaningfulValue(section.departmentId) ||
                sameId(section.departmentId, departmentId);
        });
    }

    function indexEmployees() {
        Object.keys(employeesById).forEach(function (key) {
            delete employeesById[key];
        });
        lookups.employees.forEach(function (employee) {
            const id = normalizeId(employee.id);
            if (id) {
                employeesById[id.toLowerCase()] = employee;
            }
        });
    }

    function findEmployee(employeeId) {
        const id = normalizeId(employeeId);
        return id ? employeesById[id.toLowerCase()] || null : null;
    }

    function employeeScope(employee) {
        return {
            branchId: normalizeId(employee && employee.branchId),
            departmentId: normalizeId(employee && employee.departmentId),
            sectionId: normalizeId(employee && employee.sectionId)
        };
    }

    function currentStateScope() {
        return {
            branchId: state.branchId,
            departmentId: state.departmentId,
            sectionId: state.sectionId
        };
    }

    function reconcileWithLookups() {
        if (lookups.branches.length > 0) {
            const branch = pickItem(lookups.branches, state.branchId) || lookups.branches[0] || null;
            state.branchId = branch ? String(branch.id) : "";
        }

        if (lookups.departments.length > 0) {
            let department = pickItem(lookups.departments, state.departmentId);
            if (!department) {
                department = lookups.departments.find(function (item) {
                    return lookups.sections.some(function (section) {
                        return sameId(section.departmentId, item.id);
                    });
                }) || lookups.departments[0] || null;
            }
            state.departmentId = department ? String(department.id) : "";
        }

        if (lookups.sections.length > 0) {
            const allowed = sectionsForDepartment(state.departmentId);
            const section = pickItem(allowed, state.sectionId) || allowed[0] || null;
            state.sectionId = section ? String(section.id) : "";
        }

        persistState();
    }

    function applyFilterSelection(name, values) {
        if (name !== "branch" && name !== "department" && name !== "section") {
            return;
        }

        const raw = Array.isArray(values) ? values : [values];
        const concrete = raw
            .map(normalizeId)
            .filter(function (value) {
                return value !== "" && value !== ALL_VALUE;
            });
        if (concrete.length !== 1) {
            return;
        }

        const value = concrete[0];

        if (name === "branch") {
            if (lookups.branches.length > 0) {
                const match = pickItem(lookups.branches, value);
                if (!match) {
                    return;
                }
                state.branchId = String(match.id);
            } else {
                state.branchId = value;
            }
            persistState();
            return;
        }

        if (name === "department") {
            let resolved = value;
            if (lookups.departments.length > 0) {
                const match = pickItem(lookups.departments, value);
                if (!match) {
                    return;
                }
                resolved = String(match.id);
            }
            state.departmentId = resolved;
            if (lookups.sections.length > 0) {
                const allowed = sectionsForDepartment(state.departmentId);
                const section = pickItem(allowed, state.sectionId) || allowed[0] || null;
                state.sectionId = section ? String(section.id) : "";
            }
            persistState();
            return;
        }

        let resolved = value;
        let departmentId = state.departmentId;
        if (lookups.sections.length > 0) {
            const match = pickItem(lookups.sections, value);
            if (!match) {
                return;
            }
            resolved = String(match.id);
            if (isMeaningfulValue(match.departmentId)) {
                departmentId = String(match.departmentId);
            }
        }
        state.sectionId = resolved;
        if (isMeaningfulValue(departmentId) &&
            (!isMeaningfulValue(state.departmentId) || !sameId(state.departmentId, departmentId))) {
            const department = pickItem(lookups.departments, departmentId);
            state.departmentId = department ? String(department.id) : departmentId;
        }
        persistState();
    }

    function scanFilterSelections() {
        $("[data-global-filter]").each(function () {
            const $form = $(this);
            ["branch", "department", "section"].forEach(function (name) {
                const $select = $form.find('[data-global-filter-field="' + name + '"]').first();
                if (!$select.length) {
                    return;
                }
                const raw = $select.val();
                const values = Array.isArray(raw) ? raw : (raw ? [raw] : []);
                applyFilterSelection(name, values);
            });
        });
    }

    function isSkippedModal($modal) {
        if (!$modal || !$modal.length) {
            return false;
        }
        const id = String($modal.attr("id") || "").trim().toLowerCase();
        return id !== "" && SKIPPED_MODALS.indexOf(id) >= 0;
    }

    function populateSelect($select, items, placeholder, selectedValue) {
        if (!$select || !$select.length) {
            return;
        }

        const selected = normalizeId(selectedValue);
        const current = $select.val();
        $select.empty();
        $select.append($("<option>").val("").text(placeholder));

        let matched = false;
        (items || []).forEach(function (item) {
            const id = String(item.id);
            const label = item.code
                ? item.name + " (" + item.code + ")"
                : item.name;
            $select.append($("<option>").val(id).text(label));
            if (selected && sameId(id, selected)) {
                matched = true;
            }
        });

        if (matched) {
            $select.val(selected);
        } else if (current && $select.find('option[value="' + current + '"]').length > 0) {
            $select.val(current);
        } else {
            $select.val("");
        }
    }

    function getFormFieldValue($form, fieldName) {
        const $field = $form.find('[name="' + fieldName + '"]').first();
        if (!$field.length) {
            return "";
        }
        return normalizeId($field.val());
    }

    function setExistingFormField($form, fieldName, value) {
        if (!isMeaningfulValue(value)) {
            return;
        }
        $form.find('[name="' + fieldName + '"]')
            .filter(function () {
                return !$(this).is("[data-hrm-org-select]");
            })
            .each(function () {
                const $field = $(this);
                if ($field.is("select")) {
                    const hasOption = $field.find("option").filter(function () {
                        return sameId(this.value, value);
                    }).length > 0;
                    if (hasOption) {
                        $field.val(value);
                    }
                } else {
                    $field.val(value);
                }
            });
    }

    function refreshSectionSelect($form, preferredSectionId) {
        const $section = $form.find('[data-hrm-org-select="section"]');
        if (!$section.length) {
            return "";
        }

        const $department = $form.find('[data-hrm-org-select="department"]');
        const departmentId = $department.length
            ? normalizeId($department.val())
            : getFormFieldValue($form, "DepartmentId");
        const allowed = sectionsForDepartment(departmentId);
        const current = normalizeId(preferredSectionId) || normalizeId($section.val());
        const selected = pickItem(allowed, current)
            ? current
            : (allowed[0] ? String(allowed[0].id) : "");

        populateSelect($section, allowed, "Select section", selected);
        return selected;
    }

    function applyScopeToForm($form, scope, fillExistingFields) {
        const $branch = $form.find('[data-hrm-org-select="branch"]');
        const $department = $form.find('[data-hrm-org-select="department"]');
        const $section = $form.find('[data-hrm-org-select="section"]');

        if ($branch.length) {
            populateSelect($branch, lookups.branches, "Select branch", scope.branchId);
        }
        if ($department.length) {
            populateSelect($department, lookups.departments, "Select department", scope.departmentId);
        }

        if ($section.length) {
            const departmentId = $department.length
                ? normalizeId($department.val())
                : getFormFieldValue($form, "DepartmentId");
            let sectionId = normalizeId(scope.sectionId);
            if (isMeaningfulValue(sectionId) &&
                isMeaningfulValue(departmentId) &&
                lookups.sections.length > 0) {
                const section = pickItem(lookups.sections, sectionId);
                if (section &&
                    isMeaningfulValue(section.departmentId) &&
                    !sameId(section.departmentId, departmentId)) {
                    sectionId = "";
                }
            }
            const allowed = sectionsForDepartment(departmentId);
            populateSelect(
                $section,
                allowed,
                "Select section",
                pickItem(allowed, sectionId) ? sectionId : "");
        }

        if (fillExistingFields) {
            setExistingFormField($form, "BranchId", scope.branchId);
            setExistingFormField($form, "DepartmentId", scope.departmentId);
            setExistingFormField($form, "SectionId", scope.sectionId);
        }
    }

    function isEmployeeSelect(element) {
        const $element = $(element);
        if ($element.is("[data-hrm-org-select]")) {
            return false;
        }
        const name = String(element.name || "").trim().toLowerCase();
        const id = String(element.id || "").trim().toLowerCase();
        if (name === "employeeid") {
            return true;
        }
        return id.indexOf("employee") >= 0 && id.indexOf("filter") < 0;
    }

    function findSelectedEmployee($form) {
        const $select = $form.find('select[name="EmployeeId"], select[id*="Employee"]').filter(function () {
            return isEmployeeSelect(this);
        }).first();
        if (!$select.length) {
            return null;
        }
        return findEmployee($select.val());
    }

    function ensureOrgFields($form) {
        const $modal = $form.closest(".modal");
        if (!$modal.length || isSkippedModal($modal)) {
            return;
        }
        if ($form.find("[data-hrm-org-fields]").length > 0) {
            return;
        }

        const missing = SCOPE_FIELDS.filter(function (item) {
            return $form.find('[name="' + item.field + '"]').length === 0;
        });
        if (missing.length === 0) {
            return;
        }

        const $wrap = $("<div class=\"hrm-org-scope-fields\" data-hrm-org-fields></div>");
        if (missing.some(function (item) { return item.kind === "branch"; })) {
            $wrap.append("<h3 class=\"form-section-title\">Organization</h3>");
        }
        const $grid = $("<div class=\"form-grid\"></div>");
        missing.forEach(function (item) {
            const label = item.kind.charAt(0).toUpperCase() + item.kind.slice(1);
            const $field = $("<label class=\"field\"></label>");
            $field.append($("<span></span>").text(label));
            const $select = $("<select data-hrm-org-select=\"" + item.kind + "\" name=\"" + item.field + "\"></select>");
            $select.attr("data-placeholder", "Select " + item.kind);
            $select.append($("<option value=\"\"></option>").text("Select " + item.kind));
            $field.append($select);
            $field.append("<span class=\"field-error\" data-field-error=\"" + item.field + "\"></span>");
            $grid.append($field);
        });
        $wrap.append($grid);
        $wrap.append("<div class=\"divider\"></div>");

        const $body = $form.find(".modal-body").first();
        if ($body.length) {
            const $anchor = $body.children(".form-grid, h3.form-section-title").first();
            if ($anchor.length) {
                $anchor.before($wrap);
            } else {
                $body.append($wrap);
            }
        } else {
            $form.prepend($wrap);
        }
    }

    function injectOrgFields() {
        $(".modal form").each(function () {
            ensureOrgFields($(this));
        });
    }

    function prepareModal($modal) {
        if (!$modal || !$modal.length || isSkippedModal($modal)) {
            return;
        }
        $modal.find("form").each(function () {
            const $form = $(this);
            ensureOrgFields($form);
            $form.attr("data-hrm-org-dirty", "false");
            $form.removeAttr("data-hrm-org-autofilled");
            $form.removeAttr("data-hrm-org-auto-employee-id");

            const employee = findSelectedEmployee($form);
            if (employee) {
                applyScopeToForm($form, employeeScope(employee), true);
                $form.attr("data-hrm-org-autofilled", "true");
                $form.attr("data-hrm-org-auto-employee-id", employee.id);
            } else {
                applyScopeToForm($form, currentStateScope(), true);
            }
        });
    }

    function wrapOpenModal() {
        const app = window.App;
        if (!app || typeof app.openModal !== "function" || app.openModal.__hrmOrgWrapped) {
            return;
        }
        const original = app.openModal;
        const wrapped = function ($modal) {
            const result = original.apply(this, arguments);
            const $target = $modal && $modal.jquery ? $modal : $($modal);
            prepareModal($target);
            return result;
        };
        wrapped.__hrmOrgWrapped = true;
        app.openModal = wrapped;
    }

    function getActiveFormScope() {
        const $form = $(".modal.is-open form, .modal:not([hidden]) form").filter(function () {
            return !isSkippedModal($(this).closest(".modal"));
        }).last();
        if (!$form.length) {
            return null;
        }
        return {
            branchId: getFormFieldValue($form, "BranchId"),
            departmentId: getFormFieldValue($form, "DepartmentId"),
            sectionId: getFormFieldValue($form, "SectionId"),
            dirty: $form.attr("data-hrm-org-dirty") === "true",
            autofilled: $form.attr("data-hrm-org-autofilled") === "true",
            autoEmployeeId: $form.attr("data-hrm-org-auto-employee-id") || ""
        };
    }

    function resolveScope(entries) {
        const active = getActiveFormScope();
        if (hasEmployeeTarget(entries)) {
            if (!active) {
                return null;
            }
            if (!active.dirty && !active.autofilled) {
                return null;
            }
            if (!active.dirty && active.autoEmployeeId) {
                const employeeEntry = entries.find(function (entry) {
                    return isEmployeeTargetKey(entry[0]) && isMeaningfulValue(entry[1]);
                });
                if (employeeEntry && !sameId(employeeEntry[1], active.autoEmployeeId)) {
                    return null;
                }
            }
            return {
                branchId: active.branchId,
                departmentId: active.departmentId,
                sectionId: active.sectionId
            };
        }

        if (active) {
            return {
                branchId: active.branchId || state.branchId,
                departmentId: active.departmentId || state.departmentId,
                sectionId: active.sectionId || state.sectionId
            };
        }

        return currentStateScope();
    }

    function isEmployeeTargetKey(key) {
        const normalized = String(key || "").trim().toLowerCase();
        return normalized === "employee" ||
            normalized === "employeeid" ||
            normalized === "employeeids" ||
            normalized === "employees" ||
            normalized === "fromemployeeid" ||
            normalized === "toemployeeid";
    }

    function hasEmployeeTarget(entries) {
        return entries.some(function (entry) {
            return isEmployeeTargetKey(entry[0]) && isMeaningfulValue(entry[1]);
        });
    }

    function findKey(entries, field) {
        const target = field.toLowerCase();
        const entry = entries.find(function (item) {
            return String(item[0] || "").trim().toLowerCase() === target;
        });
        return entry ? entry[0] : null;
    }

    function injectIntoObject(data) {
        const entries = Object.keys(data).map(function (key) {
            return [key, data[key]];
        });
        const scope = resolveScope(entries);
        if (!scope) {
            return data;
        }

        const result = Object.assign({}, data);
        SCOPE_FIELDS.forEach(function (item) {
            const value = scope[item.key];
            if (!isMeaningfulValue(value)) {
                return;
            }
            const existingKey = findKey(entries, item.field);
            if (existingKey) {
                if (!isMeaningfulValue(result[existingKey])) {
                    result[existingKey] = value;
                }
            } else {
                result[item.field] = value;
            }
        });
        return result;
    }

    function injectIntoPairs(pairs) {
        const entries = pairs.map(function (pair) {
            return [pair.name, pair.value];
        });
        const scope = resolveScope(entries);
        if (!scope) {
            return pairs;
        }

        const result = pairs.map(function (pair) {
            return { name: pair.name, value: pair.value };
        });
        SCOPE_FIELDS.forEach(function (item) {
            const value = scope[item.key];
            if (!isMeaningfulValue(value)) {
                return;
            }
            const existingKey = findKey(entries, item.field);
            if (existingKey) {
                const existing = result.find(function (pair) {
                    return pair.name === existingKey;
                });
                if (existing && !isMeaningfulValue(existing.value)) {
                    existing.value = value;
                }
            } else {
                result.push({ name: item.field, value: value });
            }
        });
        return result;
    }

    function injectIntoFormData(formData) {
        const entries = [];
        formData.forEach(function (value, key) {
            entries.push([key, value]);
        });
        const scope = resolveScope(entries);
        if (!scope) {
            return formData;
        }

        SCOPE_FIELDS.forEach(function (item) {
            const value = scope[item.key];
            if (!isMeaningfulValue(value)) {
                return;
            }
            const existingKey = findKey(entries, item.field);
            if (existingKey) {
                if (!isMeaningfulValue(formData.get(existingKey))) {
                    formData.set(existingKey, value);
                }
            } else {
                formData.append(item.field, value);
            }
        });
        return formData;
    }

    function injectIntoString(data) {
        const params = new URLSearchParams(String(data || ""));
        const entries = [];
        params.forEach(function (value, key) {
            entries.push([key, value]);
        });
        const scope = resolveScope(entries);
        if (!scope) {
            return data;
        }

        let changed = false;
        SCOPE_FIELDS.forEach(function (item) {
            const value = scope[item.key];
            if (!isMeaningfulValue(value)) {
                return;
            }
            const existingKey = findKey(entries, item.field);
            if (existingKey) {
                if (!isMeaningfulValue(params.get(existingKey))) {
                    params.set(existingKey, value);
                    changed = true;
                }
            } else {
                params.set(item.field, value);
                changed = true;
            }
        });
        return changed ? params.toString() : data;
    }

    function injectIntoData(data) {
        if (typeof FormData !== "undefined" && data instanceof FormData) {
            return injectIntoFormData(data);
        }
        if (typeof data === "string") {
            return injectIntoString(data);
        }
        if (Array.isArray(data)) {
            return injectIntoPairs(data);
        }
        if (data === null || data === undefined) {
            return injectIntoObject({});
        }
        if (typeof data === "object") {
            return injectIntoObject(data);
        }
        return data;
    }

    function isHrmRequestUrl(url) {
        const text = String(url || "");
        if (!text) {
            return /^\/HRM(\/|$)/i.test(window.location.pathname);
        }
        const base = text.charAt(0) === "/" || /^[a-z][a-z0-9+.-]*:\/\//i.test(text)
            ? window.location.origin
            : window.location.href;
        try {
            const parsed = new URL(text, base);
            return /^\/HRM(\/|$)/i.test(parsed.pathname);
        } catch (e) {
            return /\/HRM(\/|$)/i.test(text) ||
                /^\/HRM(\/|$)/i.test(window.location.pathname);
        }
    }

    $.ajaxPrefilter(function (options) {
        const method = String(options.type || options.method || "GET").toUpperCase();
        if (method === "GET" || method === "HEAD" || method === "OPTIONS") {
            return;
        }
        if (!isHrmRequestUrl(options.url)) {
            return;
        }

        options.data = injectIntoData(options.data);
    });

    window.HrmOrgScope = {
        get: function () {
            return {
                branchId: state.branchId,
                departmentId: state.departmentId,
                sectionId: state.sectionId
            };
        },
        getPayloadFields: function () {
            return {
                BranchId: state.branchId || null,
                DepartmentId: state.departmentId || null,
                SectionId: state.sectionId || null
            };
        },
        inject: injectIntoData,
        refresh: function () {
            prepareModal($(".modal.is-open, .modal:not([hidden])").first());
        }
    };

    const initial = loadSavedState();
    state.branchId = normalizeId(initial.branchId);
    state.departmentId = normalizeId(initial.departmentId);
    state.sectionId = normalizeId(initial.sectionId);

    $(function () {
        injectOrgFields();
        wrapOpenModal();

        $(document).on("globalfilter:changed", "[data-global-filter]", function (event, name, values) {
            applyFilterSelection(name, values);
        });

        $(document).on("change", ".modal form select", function () {
            if (!isEmployeeSelect(this)) {
                return;
            }
            const $select = $(this);
            const $form = $select.closest("form");
            const $modal = $select.closest(".modal");
            if (isSkippedModal($modal) || $form.attr("data-hrm-org-dirty") === "true") {
                return;
            }

            const employee = findEmployee($select.val());
            if (employee) {
                applyScopeToForm($form, employeeScope(employee), true);
                $form.attr("data-hrm-org-autofilled", "true");
                $form.attr("data-hrm-org-auto-employee-id", employee.id);
            } else {
                applyScopeToForm($form, currentStateScope(), true);
                $form.removeAttr("data-hrm-org-autofilled");
                $form.removeAttr("data-hrm-org-auto-employee-id");
            }
        });

        $(document).on(
            "change",
            ".modal form [name=\"BranchId\"], .modal form [name=\"DepartmentId\"], .modal form [name=\"SectionId\"]",
            function () {
                const $field = $(this);
                const $form = $field.closest("form");
                const $modal = $field.closest(".modal");
                if (isSkippedModal($modal)) {
                    return;
                }

                $form.attr("data-hrm-org-dirty", "true");
                if (!$field.is("[data-hrm-org-select]")) {
                    return;
                }

                // Modal field changes are record-level overrides only; the active
                // organization scope is driven by the global filter area.
                const kind = String($field.attr("data-hrm-org-select") || "");
                if (kind === "department") {
                    refreshSectionSelect($form);
                }
            });

        scanFilterSelections();
        prepareModal($(".modal.is-open, .modal:not([hidden])").first());
    });

    $.ajax({ url: lookupUrl, method: "GET", dataType: "json" })
        .done(function (data) {
            const payload = data || {};
            lookups.branches = Array.isArray(payload.branches) ? payload.branches : [];
            lookups.departments = Array.isArray(payload.departments) ? payload.departments : [];
            lookups.sections = Array.isArray(payload.sections) ? payload.sections : [];
            lookups.employees = Array.isArray(payload.employees) ? payload.employees : [];
            indexEmployees();
            reconcileWithLookups();
            scanFilterSelections();
            injectOrgFields();
            prepareModal($(".modal.is-open, .modal:not([hidden])").first());
        });
})(window, document);
