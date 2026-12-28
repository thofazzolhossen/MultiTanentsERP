/* =========================================================
 * HRM organization scope selector (Branch / Department / Section)
 *
 * Renders in the topbar for every HRM page. The selected ids are
 * appended to HRM create/update AJAX requests so every HRM insert
 * stores BranchId, DepartmentId and SectionId. Employee-linked
 * payloads are skipped here; the backend snapshots their values from
 * the selected employee.
 * ========================================================= */
(function (window, document) {
    "use strict";

    const root = document.getElementById("hrmOrgScope");
    const $ = window.jQuery;

    if (!root || !$) {
        return;
    }

    const STORAGE_KEY = "mt.hrm.orgScope";
    const EMPTY_GUID = "00000000-0000-0000-0000-000000000000";
    const SCOPE_FIELDS = [
        { field: "BranchId", key: "branchId" },
        { field: "DepartmentId", key: "departmentId" },
        { field: "SectionId", key: "sectionId" }
    ];

    const selects = {
        branch: root.querySelector('[data-hrm-org-scope="branch"]'),
        department: root.querySelector('[data-hrm-org-scope="department"]'),
        section: root.querySelector('[data-hrm-org-scope="section"]')
    };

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

    function sameId(a, b) {
        return String(a || "").trim().toLowerCase() === String(b || "").trim().toLowerCase();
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

    function optionLabel(item) {
        const name = item && item.name ? String(item.name) : "";
        const code = item && item.code ? String(item.code).trim() : "";
        return code ? name + " (" + code + ")" : name;
    }

    function fillSelect(select, items, emptyLabel) {
        if (!select) {
            return;
        }

        select.innerHTML = "";
        if (!items || items.length === 0) {
            const empty = document.createElement("option");
            empty.value = "";
            empty.textContent = emptyLabel;
            select.appendChild(empty);
            return;
        }

        items.forEach(function (item) {
            const option = document.createElement("option");
            option.value = String(item.id);
            option.textContent = optionLabel(item);
            select.appendChild(option);
        });
    }

    function pickItem(items, preferredId) {
        if (!items || items.length === 0) {
            return null;
        }
        if (isMeaningfulValue(preferredId)) {
            const match = items.find(function (item) {
                return sameId(item.id, preferredId);
            });
            if (match) {
                return match;
            }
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

    function refreshSections(preferredSectionId) {
        const items = sectionsForDepartment(state.departmentId);
        fillSelect(selects.section, items, "No sections");

        const preferred = pickItem(items, preferredSectionId);
        const current = pickItem(items, state.sectionId);
        const chosen = preferred || current || items[0] || null;
        state.sectionId = chosen ? String(chosen.id) : "";
        if (selects.section) {
            selects.section.value = state.sectionId;
        }
    }

    function applyLookups(saved) {
        fillSelect(selects.branch, lookups.branches, "No branches");
        fillSelect(selects.department, lookups.departments, "No departments");

        if (selects.branch) {
            selects.branch.value = state.branchId;
        }
        if (selects.department) {
            selects.department.value = state.departmentId;
        }
        refreshSections(saved.sectionId);
        persistState();
    }

    function bindSelectChange(select, handler) {
        if (!select) {
            return;
        }
        select.addEventListener("change", handler);
    }

    bindSelectChange(selects.branch, function () {
        state.branchId = selects.branch.value || "";
        persistState();
    });

    bindSelectChange(selects.department, function () {
        state.departmentId = selects.department.value || "";
        refreshSections(state.sectionId);
        persistState();
    });

    bindSelectChange(selects.section, function () {
        state.sectionId = selects.section.value || "";
        persistState();
    });

    function loadLookups() {
        const url = root.dataset.lookupsUrl;
        if (!url) {
            return;
        }

        $.ajax({ url: url, method: "GET", dataType: "json" })
            .done(function (data) {
                const payload = data || {};
                lookups.branches = Array.isArray(payload.branches) ? payload.branches : [];
                lookups.departments = Array.isArray(payload.departments) ? payload.departments : [];
                lookups.sections = Array.isArray(payload.sections) ? payload.sections : [];

                const saved = loadSavedState();
                const branch = pickItem(lookups.branches, saved.branchId) || lookups.branches[0] || null;
                state.branchId = branch ? String(branch.id) : "";

                let department = pickItem(lookups.departments, saved.departmentId);
                if (!department && lookups.departments.length > 0) {
                    department = lookups.departments.find(function (item) {
                        return lookups.sections.some(function (section) {
                            return sameId(section.departmentId, item.id);
                        });
                    }) || lookups.departments[0];
                }
                state.departmentId = department ? String(department.id) : "";
                state.sectionId = isMeaningfulValue(saved.sectionId) ? String(saved.sectionId) : "";

                applyLookups(saved);
            })
            .fail(function () {
                fillSelect(selects.branch, [], "Unavailable");
                fillSelect(selects.department, [], "Unavailable");
                fillSelect(selects.section, [], "Unavailable");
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
    state.branchId = isMeaningfulValue(initial.branchId) ? String(initial.branchId) : "";
    state.departmentId = isMeaningfulValue(initial.departmentId) ? String(initial.departmentId) : "";
    state.sectionId = isMeaningfulValue(initial.sectionId) ? String(initial.sectionId) : "";

    loadLookups();
})(window, document);
