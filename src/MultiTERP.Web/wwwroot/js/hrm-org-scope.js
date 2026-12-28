/* =========================================================
 * HRM organization scope (Branch / Department / Section)
 *
 * The active scope is taken from the HRM global filter selections
 * when a single concrete branch/department/section is chosen, and
 * falls back to the saved selection or the first available values.
 * The selected ids are appended to HRM create/update AJAX requests
 * so every HRM insert stores BranchId, DepartmentId and SectionId.
 * Employee-linked payloads are skipped here; the backend snapshots
 * their values from the selected employee.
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
    const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";
    const ALL_VALUE = "__all__";
    const SCOPE_FIELDS = [
        { field: "BranchId", key: "branchId" },
        { field: "DepartmentId", key: "departmentId" },
        { field: "SectionId", key: "sectionId" }
    ];

    const lookups = {
        branches: [],
        departments: [],
        sections: []
    };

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
        return text && text.toLowerCase() !== EMPTY_GUID ? text : "";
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
            return text !== "" && text.toLowerCase() !== EMPTY_GUID;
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
        if (hasEmployeeTarget(entries)) {
            return data;
        }

        const result = Object.assign({}, data);
        SCOPE_FIELDS.forEach(function (item) {
            const value = state[item.key];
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
        if (hasEmployeeTarget(entries)) {
            return pairs;
        }

        const result = pairs.map(function (pair) {
            return { name: pair.name, value: pair.value };
        });
        SCOPE_FIELDS.forEach(function (item) {
            const value = state[item.key];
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
        if (hasEmployeeTarget(entries)) {
            return formData;
        }

        SCOPE_FIELDS.forEach(function (item) {
            const value = state[item.key];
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
        if (hasEmployeeTarget(entries)) {
            return data;
        }

        let changed = false;
        SCOPE_FIELDS.forEach(function (item) {
            const value = state[item.key];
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
        if (!isMeaningfulValue(state.branchId) &&
            !isMeaningfulValue(state.departmentId) &&
            !isMeaningfulValue(state.sectionId)) {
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
        inject: injectIntoData
    };

    const initial = loadSavedState();
    state.branchId = normalizeId(initial.branchId);
    state.departmentId = normalizeId(initial.departmentId);
    state.sectionId = normalizeId(initial.sectionId);

    $(function () {
        $(document).on("globalfilter:changed", "[data-global-filter]", function (event, name, values) {
            applyFilterSelection(name, values);
        });
        scanFilterSelections();
    });

    $.ajax({ url: lookupUrl, method: "GET", dataType: "json" })
        .done(function (data) {
            const payload = data || {};
            lookups.branches = Array.isArray(payload.branches) ? payload.branches : [];
            lookups.departments = Array.isArray(payload.departments) ? payload.departments : [];
            lookups.sections = Array.isArray(payload.sections) ? payload.sections : [];
            reconcileWithLookups();
            scanFilterSelections();
        });
})(window, document);
