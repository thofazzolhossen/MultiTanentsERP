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

    function selectedValues(select) {
        const values = $(select).val();
        if (Array.isArray(values)) {
            return values.filter(function (value) {
                return value !== null && value !== undefined && String(value) !== "";
            }).map(String);
        }
        return values === null || values === undefined || values === ""
            ? []
            : [String(values)];
    }

    function currentSelection(select) {
        return new Set(selectedValues(select));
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

    function normalizeSelection(select, next) {
        const $select = $(select);
        if (next.has(ALL_VALUE)) {
            return new Set([ALL_VALUE]);
        }

        const totalItems = $select.find("option").not('[value="' + ALL_VALUE + '"]').length;
        const selectedItems = Array.from(next).filter(function (value) {
            return value !== ALL_VALUE;
        });

        if (selectedItems.length === 0) {
            return new Set([ALL_VALUE]);
        }
        if (totalItems > 0 && selectedItems.length === totalItems) {
            return new Set([ALL_VALUE]);
        }
        return new Set(selectedItems);
    }

    function notifySelection(select) {
        const $select = $(select);
        const name = $select.attr("data-global-filter-field");
        const $form = $select.closest("[data-global-filter]");
        if (!name || !$form.length) {
            return;
        }
        $form.trigger("globalfilter:changed", [name, selectedValues(select)]);
    }

    function syncSelectValues(select, values) {
        const $select = $(select);
        $select.data("gfNormalizing", true);
        $select.val(values);
        $select.data("gfNormalizing", false);
        select._globalFilterSelection = new Set(values);
        refreshMultiWidget(select);
    }

    function setSelection($select, values) {
        syncSelectValues($select[0], values);
    }

    function renderMultiOptions(select) {
        const $select = $(select);
        const $wrap = $select.next(".gf-multi");
        if (!$wrap.length) {
            return;
        }
        const $panel = $wrap.find(".gf-multi-panel");
        const selected = new Set(selectedValues(select));
        $panel.empty();

        $select.find("option").each(function () {
            const value = String($(this).val() === null || $(this).val() === undefined ? "" : $(this).val());
            const label = $(this).text();
            const checked = selected.has(value);
            const $option = $('<div class="gf-multi-option" role="option"></div>')
                .attr("data-value", value)
                .attr("aria-selected", checked ? "true" : "false")
                .toggleClass("is-selected", checked);
            $('<span class="gf-multi-check" aria-hidden="true"></span>').appendTo($option);
            $('<span class="gf-multi-label"></span>').text(label).appendTo($option);
            $option.appendTo($panel);
        });

        refreshMultiWidget(select);
    }

    function refreshMultiWidget(select) {
        const $select = $(select);
        const $wrap = $select.next(".gf-multi");
        if (!$wrap.length) {
            return;
        }

        const selected = new Set(selectedValues(select));
        const concrete = Array.from(selected).filter(function (value) {
            return value !== ALL_VALUE;
        });
        const isAll = selected.has(ALL_VALUE) || concrete.length === 0;
        const summary = isAll
            ? "-- All --"
            : (concrete.length > 1 ? concrete.length + " selected" : "1 selected");

        $wrap.toggleClass("is-all", isAll).toggleClass("has-value", !isAll);
        $wrap.find(".gf-multi-summary").text(summary);
        $wrap.find(".gf-multi-clear").prop("hidden", isAll);
        $wrap.find(".gf-multi-option").each(function () {
            const value = this.getAttribute("data-value");
            const checked = selected.has(value);
            $(this)
                .toggleClass("is-selected", checked)
                .attr("aria-selected", checked ? "true" : "false");
        });
    }

    function closePanels(exceptWrap) {
        $(".gf-multi.is-open").each(function () {
            const $wrap = $(this);
            if (exceptWrap && $wrap.is(exceptWrap)) {
                return;
            }
            $wrap.removeClass("is-open");
            $wrap.find(".gf-multi-panel").prop("hidden", true);
            $wrap.find(".gf-multi-control").attr("aria-expanded", "false");
        });
    }

    function togglePanel(select) {
        const $wrap = $(select).next(".gf-multi");
        if (!$wrap.length) {
            return;
        }
        const opening = !$wrap.hasClass("is-open");
        closePanels($wrap);
        $wrap.toggleClass("is-open", opening);
        $wrap.find(".gf-multi-panel").prop("hidden", !opening);
        $wrap.find(".gf-multi-control").attr("aria-expanded", opening ? "true" : "false");
    }

    function ensureMultiWidget(select) {
        const $select = $(select);
        if ($select.data("gfWidgetReady")) {
            return;
        }
        $select.data("gfWidgetReady", true);

        const $wrap = $('<div class="gf-multi"></div>');
        const $control = $(
            '<button type="button" class="gf-multi-control" aria-haspopup="listbox" aria-expanded="false">' +
                '<span class="gf-multi-summary">-- All --</span>' +
                '<span class="gf-multi-arrow" aria-hidden="true"></span>' +
            "</button>"
        );
        const $clear = $(
            '<button type="button" class="gf-multi-clear" aria-label="Clear selection" title="Clear selection" hidden>&times;</button>'
        );
        const $panel = $('<div class="gf-multi-panel" role="listbox" aria-multiselectable="true" hidden></div>');

        $select.hide().after($wrap);
        $wrap.append($control, $clear, $panel);

        $control.on("click", function () {
            togglePanel(select);
        });

        $control.on("keydown", function (event) {
            if (event.key === "Enter" || event.key === " ") {
                event.preventDefault();
                togglePanel(select);
            } else if (event.key === "Escape") {
                closePanels();
            }
        });

        $clear.on("click", function (event) {
            event.preventDefault();
            event.stopPropagation();
            syncSelectValues(select, [ALL_VALUE]);
            notifySelection(select);
            closePanels();
        });

        $panel.on("click", ".gf-multi-option", function (event) {
            event.preventDefault();
            event.stopPropagation();
            const value = this.getAttribute("data-value");
            const current = currentSelection(select);
            let values;
            if (value === ALL_VALUE) {
                values = [ALL_VALUE];
            } else {
                const next = new Set(Array.from(current).filter(function (item) {
                    return item !== ALL_VALUE;
                }));
                if (next.has(value)) {
                    next.delete(value);
                } else {
                    next.add(value);
                }
                values = next.size > 0 ? Array.from(next) : [ALL_VALUE];
            }
            $select.val(values).trigger("change");
        });

        renderMultiOptions(select);
    }

    function setupMultiSelect(select) {
        const $select = $(select);
        if ($select.data("gfMultiReady")) {
            return;
        }
        $select.data("gfMultiReady", true);
        select._globalFilterSelection = currentSelection(select);

        ensureMultiWidget(select);

        $select.on("change", function () {
            if ($select.data("gfNormalizing")) {
                return;
            }

            const next = currentSelection(select);
            const desired = normalizeSelection(select, next);
            if (!setsEqual(desired, next)) {
                syncSelectValues(select, Array.from(desired));
            } else {
                select._globalFilterSelection = desired;
                refreshMultiWidget(select);
            }
            notifySelection(select);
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
        $select.val([ALL_VALUE]);
        select._globalFilterSelection = new Set([ALL_VALUE]);
        renderMultiOptions(select);
    }

    function setAll(form) {
        $(form).find("select[data-filter-multi]").each(function () {
            syncSelectValues(this, [ALL_VALUE]);
            notifySelection(this);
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

    function populateSingleSelect(select, items) {
        if (!select) {
            return;
        }
        const $select = $(select);
        if ($select.is("[multiple]")) {
            populateMultiSelect(select, items);
            return;
        }
        const placeholder = $select.attr("data-placeholder") || "";
        const current = $select.val();
        $select.empty();
        $select.append($("<option>").val("").text(placeholder));
        (items || []).forEach(function (item) {
            if (!item || item.id === null || item.id === undefined) {
                return;
            }
            $select.append($("<option>").val(item.id).text(item.name || item.label || item.id));
        });
        if (current) {
            $select.val(current);
        }
        if (typeof window.syncSelect2 === "function") {
            window.syncSelect2($select);
        }
    }

    function populateExtraSources($form, data) {
        $form.find("select[data-global-filter-source]").each(function () {
            const select = this;
            const source = $(select).attr("data-global-filter-source");
            if (!source) {
                return;
            }
            let items = [];
            if (source === "leaveYearOptions") {
                const currentYear = new Date().getFullYear();
                items = (data.leaveYearOptions || [])
                    .map(function (option) {
                        const year = option && option.year !== undefined ? option.year : null;
                        if (year === null || year === undefined) {
                            return null;
                        }
                        const yearText = String(year);
                        const name = option.name ? String(option.name).trim() : "";
                        return {
                            id: yearText,
                            name: name && name !== yearText
                                ? name + " (" + yearText + ")"
                                : yearText,
                            isCurrent: option.isCurrent === true,
                            isClosed: option.isClosed === true,
                            isActive: option.isActive !== false
                        };
                    })
                    .filter(function (item) { return item !== null; });
            } else if (source === "years" || source === "previousYears") {
                const currentYear = new Date().getFullYear();
                items = (data.years || [])
                    .filter(function (year) {
                        return source === "previousYears" ? Number(year) < currentYear : true;
                    })
                    .map(function (year) {
                        return { id: String(year), name: String(year) };
                    });
            } else if (source === "leaveTypes") {
                items = (data.leaveTypes || []).map(function (type) {
                    return {
                        id: type.id,
                        name: (type.name || "") + (type.code ? " (" + type.code + ")" : "")
                    };
                });
            } else {
                items = (data[source] || []).map(function (item) {
                    if (item === null || typeof item !== "object") {
                        return { id: String(item), name: String(item) };
                    }
                    return {
                        id: item.id,
                        name: item.name || item.label || item.id
                    };
                });
            }
            populateSingleSelect(select, items);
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
                    populateExtraSources($form, data);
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
        const range = String($form.data("default-range") || "single").toLowerCase();
        if (range === "none") {
            setDateValue(field($form, "fromDate"), "");
            setDateValue(field($form, "toDate"), "");
            return;
        }
        const date = defaultDate || $form.data("gfDefaultDate") || new Date().toISOString().slice(0, 10);
        $form.data("gfDefaultDate", date);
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
            const values = selectedValues($select[0]).filter(function (value) {
                return value !== ALL_VALUE;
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

    function bindGlobalDismiss() {
        if (document.documentElement.dataset.gfMultiDismissBound === "true") {
            return;
        }
        document.documentElement.dataset.gfMultiDismissBound = "true";

        $(document).on("click", function (event) {
            if (!$(event.target).closest(".gf-multi").length) {
                closePanels();
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape") {
                closePanels();
            }
        });
    }

    $(function () {
        bindGlobalDismiss();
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
