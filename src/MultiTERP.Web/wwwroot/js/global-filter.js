/* =========================================================
 * Global reusable multi-select filter section
 * Exposes window.GlobalFilter for any page using the shared
 * _GlobalFilter.cshtml partial.
 * ========================================================= */
(function (window, document) {
    "use strict";

    const $ = window.jQuery;
    if (!$) {
        console.error("global-filter.js requires jQuery.");
        return;
    }

    const ALL_VALUE = "__all__";
    const multiNames = ["branch", "department", "section", "employee"];
    const multiQueryKeys = {
        branch: "branchIds",
        department: "departmentIds",
        section: "sectionIds",
        employee: "employeeIds"
    };

    function field(form, name) {
        return $(form).find('[data-global-filter-field="' + name + '"]').first();
    }

    function setDateValue($input, value) {
        if (!$input || !$input.length) {
            return;
        }
        $input.val(value || "");
        $input.trigger("input").trigger("change");
    }

    function setSelection($select, values) {
        $select.data("gfNormalizing", true);
        $select.val(values);
        if (typeof window.syncSelect2 === "function") {
            window.syncSelect2($select);
        }
        $select.data("gfNormalizing", false);
    }

    function currentSelection(select) {
        const values = $(select).val();
        if (Array.isArray(values)) {
            return new Set(values.filter(Boolean));
        }
        return new Set(values ? [values] : []);
    }

    function setsEqual(a, b) {
        if (a.size !== b.size) {
            return false;
        }
        for (const value of a) {
            if (!b.has(value)) {
                return false;
            }
        }
        return true;
    }

    function setupMultiSelect(select) {
        const $select = $(select);
        if ($select.data("gfMultiReady")) {
            return;
        }
        $select.data("gfMultiReady", true);
        select._globalFilterSelection = currentSelection(select);

        $select.on("change", function () {
            if ($select.data("gfNormalizing")) {
                select._globalFilterSelection = currentSelection(select);
                return;
            }

            const previous = select._globalFilterSelection || new Set();
            const next = currentSelection(select);
            const totalItems = $select.find('option').not('[value="' + ALL_VALUE + '"]').length;
            const allPreviously = previous.has(ALL_VALUE);
            const allNow = next.has(ALL_VALUE);
            const selectedItems = Array.from(next).filter(function (value) {
                return value !== ALL_VALUE;
            });

            let desired;
            if (allNow && !allPreviously) {
                desired = new Set([ALL_VALUE]);
            } else if (allNow && allPreviously && selectedItems.length > 0) {
                desired = new Set(selectedItems);
            } else if (!allNow && selectedItems.length === 0) {
                desired = new Set([ALL_VALUE]);
            } else if (!allNow && totalItems > 0 && selectedItems.length === totalItems) {
                desired = new Set([ALL_VALUE]);
            } else {
                desired = next;
            }

            if (!setsEqual(desired, next)) {
                setSelection($select, Array.from(desired));
            }
            select._globalFilterSelection = desired;
        });
    }

    function populateMultiSelect(select, items) {
        if (!select) {
            return;
        }
        const $select = $(select);
        $select.empty();
        $select.append($("<option>").val(ALL_VALUE).prop("selected", true).text("Select All"));
        (items || []).forEach(function (item) {
            if (!item || item.id === null || item.id === undefined) {
                return;
            }
            $select.append($("<option>").val(item.id).text(item.name || item.label || item.id));
        });
        select._globalFilterSelection = new Set([ALL_VALUE]);
        if (typeof window.refreshSelect2 === "function") {
            window.refreshSelect2($select);
        }
    }

    function setAll(form) {
        $(form).find("select[data-filter-multi]").each(function () {
            const $select = $(this);
            const select = this;
            $select.data("gfNormalizing", true);
            $select.val([ALL_VALUE]);
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2($select);
            }
            $select.data("gfNormalizing", false);
            select._globalFilterSelection = new Set([ALL_VALUE]);
        });
    }

    function setupForm(form) {
        const $form = $(form);
        if ($form.data("gfFormReady")) {
            return;
        }
        $form.data("gfFormReady", true);
        $form.find("select[data-filter-multi]").each(function () {
            setupMultiSelect(this);
        });

        $form.on("click", '[data-global-filter-action="reset"]', function (event) {
            event.preventDefault();
            reset($form, $form.data("gfDefaultDate"));
            $form.trigger("globalfilter:reset");
        });
    }

    function resolveDefaultDate(form) {
        const $form = $(form);
        const fallback = typeof App !== "undefined" && typeof App.localTodayIso === "function"
            ? App.localTodayIso()
            : new Date().toISOString().slice(0, 10);
        const url = $form.data("default-date-url");
        if (!url) {
            return Promise.resolve(fallback);
        }

        return new Promise(function (resolve) {
            const ajax = typeof App !== "undefined" && typeof App.ajax === "function"
                ? App.ajax
                : function (options) { return $.ajax(options); };
            ajax({ url: url, method: "GET" })
                .done(function (data) {
                    const date = data && data.date;
                    resolve(/^\d{4}-\d{2}-\d{2}$/.test(date || "") ? date : fallback);
                })
                .fail(function () {
                    resolve(fallback);
                });
        });
    }

    function loadLookups(form) {
        const $form = $(form);
        const url = $form.data("lookups-url");
        if (!url) {
            return Promise.resolve(null);
        }

        const ajax = typeof App !== "undefined" && typeof App.ajax === "function"
            ? App.ajax
            : function (options) { return $.ajax(options); };
        const toast = typeof App !== "undefined" && typeof App.toast === "function"
            ? App.toast
            : function () { };

        return new Promise(function (resolve) {
            ajax({ url: url, method: "GET" })
                .done(function (data) {
                    data = data || {};
                    populateMultiSelect(field($form, "branch")[0], data.branches || []);
                    populateMultiSelect(field($form, "department")[0], data.departments || []);
                    populateMultiSelect(field($form, "section")[0], data.sections || []);
                    const employees = (data.employees || []).map(function (employee) {
                        return {
                            id: employee.id,
                            name: employee.employeeNo
                                ? employee.employeeNo + " - " + employee.name
                                : employee.name
                        };
                    });
                    populateMultiSelect(field($form, "employee")[0], employees);
                    resolve(data);
                })
                .fail(function () {
                    toast("error", "Failed to load filter options.");
                    resolve(null);
                });
        });
    }

    function setDefaultDates(form, defaultDate) {
        const $form = $(form);
        const date = defaultDate || $form.data("gfDefaultDate") || new Date().toISOString().slice(0, 10);
        $form.data("gfDefaultDate", date);
        const range = String($form.data("default-range") || "single").toLowerCase();
        const fromDate = range === "month" ? date.slice(0, 8) + "01" : date;
        setDateValue(field($form, "fromDate"), fromDate);
        setDateValue(field($form, "toDate"), date);
    }

    function reset(form, defaultDate) {
        const $form = $(form);
        setDefaultDates($form, defaultDate);
        setAll($form);
        $form.find('[data-global-filter-field]').each(function () {
            const $el = $(this);
            const name = this.getAttribute("data-global-filter-field");
            if (name === "fromDate" || name === "toDate") {
                return;
            }
            if (multiNames.indexOf(name) >= 0) {
                return;
            }
            if ($el.is("select")) {
                const isMulti = $el.is("[multiple]");
                if (isMulti) {
                    $el.find("option").prop("selected", false);
                    const $all = $el.find('option[value="' + ALL_VALUE + '"]');
                    if ($all.length) {
                        $all.prop("selected", true);
                    }
                    if (typeof window.syncSelect2 === "function") {
                        window.syncSelect2($el);
                    }
                } else {
                    $el.val("");
                    if (typeof window.syncSelect2 === "function") {
                        window.syncSelect2($el);
                    }
                }
            } else if ($el.is("input[type=date]")) {
                setDateValue($el, "");
            } else if ($el.is("input, textarea")) {
                $el.val("");
            }
        });
    }

    function getQuery(form) {
        const $form = $(form);
        const query = {};
        const fromDate = field($form, "fromDate").val();
        const toDate = field($form, "toDate").val();
        if (fromDate) {
            query.fromDate = fromDate;
        }
        if (toDate) {
            query.toDate = toDate;
        }

        multiNames.forEach(function (name) {
            const $select = field($form, name);
            if (!$select.length) {
                return;
            }
            const values = ($select.val() || []).filter(function (value) {
                return value && value !== ALL_VALUE;
            });
            if (values.length > 0) {
                query[multiQueryKeys[name]] = values;
            }
        });

        $form.find('[data-global-filter-field]').each(function () {
            const $el = $(this);
            const name = this.getAttribute("data-global-filter-field");
            if (!name || name === "fromDate" || name === "toDate" || multiNames.indexOf(name) >= 0) {
                return;
            }
            const value = $el.val();
            if (Array.isArray(value)) {
                const values = value.filter(function (item) {
                    return item && item !== ALL_VALUE;
                });
                if (values.length > 0) {
                    query[name] = values;
                }
            } else if (value) {
                query[name] = value;
            }
        });

        return query;
    }

    $(function () {
        $("[data-global-filter]").each(function () {
            setupForm(this);
        });
    });

    window.GlobalFilter = {
        ALL_VALUE: ALL_VALUE,
        setup: function (root) {
            const $root = $(root || document);
            $root.find("[data-global-filter]").addBack("[data-global-filter]").each(function () {
                setupForm(this);
            });
        },
        resolveDefaultDate: resolveDefaultDate,
        loadLookups: loadLookups,
        setDefaultDates: setDefaultDates,
        reset: reset,
        getQuery: getQuery,
        setAll: setAll,
        setDateValue: setDateValue
    };
})(window, document);

