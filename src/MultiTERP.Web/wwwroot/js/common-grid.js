/* =========================================================
 * MultiTERP - reusable AG Grid
 * ---------------------------------------------------------
 * Every list page uses the same grid shell, theme, toolbar,
 * serial column, checkbox filter, pagination and export.
 *
 * Page usage:
 *   <div id="CustomersGrid"></div>
 *
 *   window.initGrid("CustomersGrid", {
 *       title: "Customers",
 *       width: "100%",      // optional, default "100%"
 *       maxWidth: 1600,     // optional, default no cap
 *       rowData: data,
 *       columnDefs: [ ... ]
 *   });
 *
 * Global defaults can be changed once, before pages run:
 *   CommonGrid.configure({ pageSize: 25, maxHeight: 720 });
 *
 * By default the grid height follows the visible rows (minHeight 190px,
 * maxHeight 620px). Pass height: "560px" to lock a fixed height instead.
 *
 * By default the grid card fills the page width. Pass width: "90%" or
 * maxWidth: 1600 to constrain it per page.
 *
 * Large tables (10k+ rows) should page on the server instead of passing all
 * rows at once:
 *   window.initGrid("LeadsGrid", {
 *       rowModelType: "infinite",
 *       dataSource: { getRows: function (params) { ... } },
 *       cacheBlockSize: 100,
 *       pageSize: 50,
 *       onSearch: function (text) { ... },   // server-side search
 *       onExport: function (gridApi) { ... } // server-side CSV
 *   });
 * ========================================================= */
(function (window, document) {
    "use strict";

    if (!window.agGrid) {
        console.error("common-grid.js: AG Grid is not loaded. Include ag-grid-community before this file.");
    }

    /* -----------------------------------------------------
     * Icons (Font Awesome)
     * --------------------------------------------------- */
    const icons = {
        search: '<i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i>',
        download: '<i class="fa-solid fa-file-csv" aria-hidden="true"></i>'
    };

    /* -----------------------------------------------------
     * Small helpers
     * --------------------------------------------------- */
    function isPlainObject(value) {
        return value !== null && typeof value === "object" && !Array.isArray(value);
    }

    function mergeDeep(base, override) {
        const result = Object.assign({}, base);
        if (!override) {
            return result;
        }

        Object.keys(override).forEach(function (key) {
            const baseValue = base ? base[key] : undefined;
            const overrideValue = override[key];

            if (isPlainObject(baseValue) && isPlainObject(overrideValue)) {
                result[key] = mergeDeep(baseValue, overrideValue);
            } else {
                result[key] = overrideValue;
            }
        });

        return result;
    }

    function assignDeep(target, source) {
        if (!source) {
            return target;
        }

        Object.keys(source).forEach(function (key) {
            if (isPlainObject(target[key]) && isPlainObject(source[key])) {
                assignDeep(target[key], source[key]);
            } else {
                target[key] = source[key];
            }
        });

        return target;
    }

    function escapeHtml(value) {
        return String(value === null || value === undefined ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function formatCount(template, count) {
        if (typeof template === "function") {
            return template(count);
        }

        return String(template || "Showing {count} entries").replace("{count}", count);
    }

    /* =====================================================
     * CheckboxSetFilter
     * A checkbox list with search, select-all and clear.
     * =================================================== */
    class CheckboxSetFilter {
        init(params) {
            this.params = params;
            this.values = [];
            this.selected = new Set();
            this.filterActive = false;

            params.api.forEachNode((node) => {
                const value = params.getValue(node);
                if (value !== null && value !== undefined) {
                    const text = String(value);
                    if (this.values.indexOf(text) === -1) {
                        this.values.push(text);
                    }
                }
            });

            this.values.sort();
            this.values.forEach(function (value) {
                this.selected.add(value);
            }, this);

            this.eGui = document.createElement("div");
            this.eGui.className = "cg-filter";
            this.eGui.innerHTML =
                '<div class="cg-filter-search">' +
                    icons.search +
                    '<input type="text" class="cg-filter-input" placeholder="Search..." autocomplete="off">' +
                "</div>" +
                '<div class="cg-filter-toolbar">' +
                    '<label class="cg-filter-selectall">' +
                        '<input type="checkbox" class="cg-filter-selectall-input">' +
                        "<span>Select All</span>" +
                    "</label>" +
                    '<span class="cg-filter-count"></span>' +
                "</div>" +
                '<div class="cg-filter-values"></div>' +
                '<div class="cg-filter-footer">' +
                    '<button type="button" class="cg-filter-clear">Clear filter</button>' +
                    '<button type="button" class="cg-filter-apply">Apply</button>' +
                "</div>";

            this.searchBox = this.eGui.querySelector(".cg-filter-input");
            this.selectAll = this.eGui.querySelector(".cg-filter-selectall-input");
            this.valueContainer = this.eGui.querySelector(".cg-filter-values");
            this.countLabel = this.eGui.querySelector(".cg-filter-count");
            this.clearBtn = this.eGui.querySelector(".cg-filter-clear");
            this.applyBtn = this.eGui.querySelector(".cg-filter-apply");

            ["keydown", "keyup", "keypress", "mousedown", "click"].forEach(function (eventType) {
                this.searchBox.addEventListener(eventType, function (event) {
                    event.stopPropagation();
                });
            }, this);

            this.searchBox.addEventListener("input", this.renderValues.bind(this));

            this.selectAll.addEventListener("change", function () {
                const visibleValues = this.getVisibleValues();
                if (this.selectAll.checked) {
                    visibleValues.forEach(function (value) {
                        this.selected.add(value);
                    }, this);
                } else {
                    visibleValues.forEach(function (value) {
                        this.selected.delete(value);
                    }, this);
                }

                this.updateFilterState();
                this.renderValues();
                this.params.filterChangedCallback();
            }.bind(this));

            this.clearBtn.addEventListener("click", function () {
                this.selected.clear();
                this.values.forEach(function (value) {
                    this.selected.add(value);
                }, this);
                this.searchBox.value = "";
                this.updateFilterState();
                this.renderValues();
                this.params.filterChangedCallback();
            }.bind(this));

            this.applyBtn.addEventListener("click", function () {
                if (typeof this.params.hidePopup === "function") {
                    this.params.hidePopup();
                }
            }.bind(this));

            this.renderValues();
        }

        getGui() {
            return this.eGui;
        }

        getVisibleValues() {
            const search = this.searchBox.value.trim().toLowerCase();
            if (!search) {
                return this.values;
            }

            return this.values.filter(function (value) {
                return value.toLowerCase().indexOf(search) !== -1;
            });
        }

        renderValues() {
            const visibleValues = this.getVisibleValues();
            this.valueContainer.innerHTML = "";

            if (visibleValues.length === 0) {
                const emptyState = document.createElement("div");
                emptyState.className = "cg-filter-empty";
                emptyState.textContent = "No matches found";
                this.valueContainer.appendChild(emptyState);
                this.updateSelectAll();
                this.updateCountLabel();
                return;
            }

            visibleValues.forEach(function (value) {
                const label = document.createElement("label");
                label.className = "cg-filter-row";

                const checkbox = document.createElement("input");
                checkbox.type = "checkbox";
                checkbox.className = "cg-filter-check";
                checkbox.checked = this.selected.has(value);

                const text = document.createElement("span");
                text.className = "cg-filter-text";
                text.textContent = value;

                checkbox.addEventListener("change", function () {
                    if (checkbox.checked) {
                        this.selected.add(value);
                    } else {
                        this.selected.delete(value);
                    }

                    this.updateFilterState();
                    this.updateSelectAll();
                    this.updateCountLabel();
                    this.params.filterChangedCallback();
                }.bind(this));

                label.appendChild(checkbox);
                label.appendChild(text);
                this.valueContainer.appendChild(label);
            }, this);

            this.updateSelectAll();
            this.updateCountLabel();
        }

        updateSelectAll() {
            const visibleValues = this.getVisibleValues();
            if (visibleValues.length === 0) {
                this.selectAll.checked = false;
                this.selectAll.indeterminate = false;
                return;
            }

            const selectedCount = visibleValues.filter(function (value) {
                return this.selected.has(value);
            }, this).length;

            if (selectedCount === visibleValues.length) {
                this.selectAll.checked = true;
                this.selectAll.indeterminate = false;
            } else if (selectedCount === 0) {
                this.selectAll.checked = false;
                this.selectAll.indeterminate = false;
            } else {
                this.selectAll.checked = false;
                this.selectAll.indeterminate = true;
            }
        }

        updateCountLabel() {
            const visibleValues = this.getVisibleValues();
            const selectedCount = visibleValues.filter(function (value) {
                return this.selected.has(value);
            }, this).length;

            this.countLabel.textContent = selectedCount + " of " + visibleValues.length;
        }

        updateFilterState() {
            this.filterActive = this.selected.size !== this.values.length;
        }

        isFilterActive() {
            return this.filterActive;
        }

        doesFilterPass(params) {
            if (!this.filterActive) {
                return true;
            }

            const value = String(this.params.getValue(params.node));
            return this.selected.has(value);
        }

        getModel() {
            return !this.filterActive ? null : { values: Array.from(this.selected) };
        }

        setModel(model) {
            this.selected.clear();

            if (!model) {
                this.values.forEach(function (value) {
                    this.selected.add(value);
                }, this);
                this.filterActive = false;
            } else {
                (model.values || []).forEach(function (value) {
                    this.selected.add(String(value));
                }, this);
                this.filterActive = true;
            }

            if (this.searchBox) {
                this.renderValues();
            }
        }

        getModelAsString() {
            if (!this.filterActive) {
                return "";
            }

            return this.selected.size + " selected";
        }

        afterGuiAttached() {
            const self = this;
            setTimeout(function () {
                self.searchBox.focus();
            }, 50);
        }
    }

    /* =====================================================
     * Global defaults
     * =================================================== */
    const defaults = {
        // "auto" sizes the grid to the visible rows (clamped by minHeight/maxHeight).
        // Pass a fixed value such as "560px" to lock the height instead.
        height: "auto",
        // "100%" makes the card fill the page. Pass any CSS width such as
        // "90%" or 1400, and optionally cap it with maxWidth.
        width: "100%",
        maxWidth: null,
        minHeight: 190,
        maxHeight: 620,
        rowHeight: 44,
        headerHeight: 42,
        paginationPanelHeight: 46,
        showSearch: true,
        showExport: true,
        showSerialColumn: true,
        exportFileName: null,
        searchPlaceholder: "Search...",
        pageSize: 10,
        pageSizes: [10, 20, 50, 100, 200, 500, 1000],
        countLabel: "Showing {count} entries",
        defaultColDef: {
            editable: false,
            filter: CheckboxSetFilter,
            sortable: true,
            resizable: true,
            cellStyle: {
                borderRight: "1px solid #DCE7E4",
                borderBottom: "1px solid #EEF5F2",
                display: "flex",
                alignItems: "center"
            }
        },
        gridOptions: {
            // Keep each column at a readable width. When the total width exceeds
            // the container the grid shows a horizontal scrollbar instead of
            // clipping the remaining columns.
            alwaysShowHorizontalScroll: false,
            suppressHorizontalScroll: false,
            // Let users select and copy text inside cells (error messages, IDs,
            // dates) in every grid.
            enableCellTextSelection: true,
            ensureDomOrder: true,
            animateRows: true,
            localeText: { noRowsToShow: "No records found" }
        }
    };

    const serialColumn = {
        headerName: "S.No",
        valueGetter: "node.rowIndex + 1",
        width: 80,
        minWidth: 70,
        maxWidth: 90,
        flex: 0,
        filter: false,
        sortable: false,
        resizable: false,
        cellStyle: {
            borderLeft: "1px solid #DCE7E4",
            borderRight: "1px solid #DCE7E4",
            borderBottom: "1px solid #EEF5F2",
            display: "flex",
            alignItems: "center",
            justifyContent: "center",
            fontWeight: "600",
            color: "#5F7A76"
        }
    };

    /* =====================================================
     * Shared cell helpers
     * =================================================== */
    function statusBadge(isActive, activeText, inactiveText) {
        const active = isActive === true || isActive === 1 || isActive === "true" || isActive === "True";
        return '<span class="badge ' + (active ? "badge-success" : "badge-muted") + '">' +
            escapeHtml(active ? (activeText || "Active") : (inactiveText || "Inactive")) +
            "</span>";
    }

    const COLOR_BADGE_PALETTE = [
        "badge-info",
        "badge-tenant",
        "badge-purple",
        "badge-orange",
        "badge-warning",
        "badge-pink",
        "badge-indigo",
        "badge-success"
    ];

    function colorBadgeClass(text) {
        const value = String(text || "").trim();
        if (!value) {
            return "badge-muted";
        }

        const key = value.toLowerCase();

        if (/(won|closed won|converted|success|qualified|active)/.test(key)) {
            return "badge-success";
        }
        if (/(lost|closed lost|rejected|inactive|dead)/.test(key)) {
            return "badge-danger";
        }
        if (/(new|open|lead|prospect|inquiry|enquiry)/.test(key)) {
            return "badge-info";
        }
        if (/(proposal|negotiation|follow|pending|warm)/.test(key)) {
            return "badge-warning";
        }
        if (/(contact|meeting|demo|discovery)/.test(key)) {
            return "badge-purple";
        }

        let hash = 0;
        for (let i = 0; i < key.length; i += 1) {
            hash = ((hash << 5) - hash) + key.charCodeAt(i);
            hash |= 0;
        }

        return COLOR_BADGE_PALETTE[Math.abs(hash) % COLOR_BADGE_PALETTE.length];
    }

    function colorBadge(text) {
        const value = text == null ? "" : String(text).trim();
        if (!value) {
            return '<span class="badge badge-muted">-</span>';
        }

        return '<span class="badge ' + colorBadgeClass(value) + '">' + escapeHtml(value) + "</span>";
    }

    const MONTH_NAMES = ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                         "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    function parseDateValue(value) {
        if (value instanceof Date) {
            return value;
        }

        if (typeof value === "string" && /^\d{4}-\d{2}-\d{2}$/.test(value)) {
            const parts = value.split("-").map(Number);
            return new Date(parts[0], parts[1] - 1, parts[2]);
        }

        return new Date(value);
    }

    function formatDisplayDate(parsed) {
        return String(parsed.getDate()).padStart(2, "0") + "-" +
            MONTH_NAMES[parsed.getMonth()] + "-" + parsed.getFullYear();
    }

    function startOfDay(dateValue) {
        return new Date(dateValue.getFullYear(), dateValue.getMonth(), dateValue.getDate());
    }

    function dayDiffFromToday(value) {
        if (!value) {
            return null;
        }

        const parsed = parseDateValue(value);
        if (isNaN(parsed.getTime())) {
            return null;
        }

        const today = startOfDay(new Date());
        const target = startOfDay(parsed);
        return Math.round((target - today) / 86400000);
    }

    function isTruthyFlag(value) {
        return value === true || value === 1 || value === "true" || value === "True";
    }

    function followUpTone(followUpDate, isConverted) {
        if (isTruthyFlag(isConverted)) {
            return { className: "badge-success", label: "Converted", blink: false, dayDiff: dayDiffFromToday(followUpDate) };
        }

        const dayDiff = dayDiffFromToday(followUpDate);
        if (dayDiff === null) {
            return { className: "badge-muted", label: "Open", blink: false, dayDiff: null };
        }

        if (dayDiff < 0) {
            return { className: "badge-danger", label: "Overdue", blink: false, dayDiff: dayDiff };
        }

        if (dayDiff === 0) {
            return { className: "badge-warning", label: "Due today", blink: true, dayDiff: dayDiff };
        }

        return { className: "badge-info", label: "Upcoming", blink: false, dayDiff: dayDiff };
    }

    function relativeDayBadge(value, isConverted) {
        const tone = followUpTone(value, isConverted);
        if (tone.dayDiff === null || tone.dayDiff === undefined) {
            return "";
        }

        return '<span class="badge cg-date-diff-badge ' + tone.className + (tone.blink ? " badge-blink" : "") + '">' +
            escapeHtml(String(Math.abs(tone.dayDiff))) +
            "</span>";
    }

    function followUpStatusBadge(followUpDate, isConverted) {
        const tone = followUpTone(followUpDate, isConverted);
        return '<span class="badge ' + tone.className + (tone.blink ? " badge-blink" : "") + '">' +
            escapeHtml(tone.label) +
            "</span>";
    }

    function date(value) {
        if (!value) {
            return "-";
        }

        const parsed = parseDateValue(value);
        if (isNaN(parsed.getTime())) {
            return String(value);
        }

        return formatDisplayDate(parsed);
    }

    function dateTime(value) {
        if (!value) {
            return "-";
        }

        const parsed = parseDateValue(value);
        if (isNaN(parsed.getTime())) {
            return String(value);
        }

        return formatDisplayDate(parsed) + " " + parsed.toLocaleTimeString([], {
            hour: "2-digit",
            minute: "2-digit"
        });
    }

    function number(value, decimals) {
        if (value === null || value === undefined || value === "") {
            return "-";
        }

        const parsed = Number(value);
        if (isNaN(parsed)) {
            return String(value);
        }

        return parsed.toLocaleString(undefined, {
            minimumFractionDigits: decimals === undefined ? 2 : decimals,
            maximumFractionDigits: decimals === undefined ? 2 : decimals
        });
    }

    function actionsColumn(options) {
        const opts = Object.assign({
            headerName: "Actions",
            flex: 1,
            minWidth: 130,
            canEdit: true,
            canDelete: true,
            editText: "Edit",
            deleteText: "Delete",
            editHref: null,
            onEdit: null,
            onDelete: null
        }, options || {});

        return {
            headerName: opts.headerName,
            flex: opts.flex,
            minWidth: opts.minWidth,
            filter: false,
            sortable: false,
            resizable: false,
            cellRenderer: function (params) {
                if (!params.data) {
                    return "";
                }

                const wrap = document.createElement("div");
                wrap.className = "cg-row-actions";

                if (opts.canEdit) {
                    const edit = document.createElement(opts.editHref ? "a" : "button");
                    edit.className = "btn btn-sm btn-outline";
                    edit.textContent = opts.editText;

                    if (opts.editHref) {
                        edit.href = typeof opts.editHref === "function"
                            ? opts.editHref(params.data, params)
                            : String(opts.editHref).replace("{id}", params.data.id);
                    } else {
                        edit.type = "button";
                        edit.addEventListener("click", function () {
                            if (typeof opts.onEdit === "function") {
                                opts.onEdit(params.data, params);
                            }
                        });
                    }

                    wrap.appendChild(edit);
                }

                if (opts.canDelete) {
                    const remove = document.createElement("button");
                    remove.type = "button";
                    remove.className = "btn btn-sm btn-danger";
                    remove.textContent = opts.deleteText;
                    remove.addEventListener("click", function () {
                        if (typeof opts.onDelete === "function") {
                            opts.onDelete(params.data, params);
                        }
                    });
                    wrap.appendChild(remove);
                }

                return wrap;
            }
        };
    }

    /* =====================================================
     * Grid shell
     * =================================================== */
    function buildShell(gridDiv, gridId, cfg) {
        const wrapper = document.createElement("div");
        wrapper.className = "card cg-card";
        wrapper.innerHTML =
            '<div class="cg-head">' +
                '<div class="cg-head-main">' +
                    '<h5 class="cg-title" id="' + gridId + '_title"></h5>' +
                    '<span class="cg-count" id="' + gridId + '_rowCount">Loading entries...</span>' +
                "</div>" +
                '<div class="cg-actions">' +
                    (cfg.showSearch
                        ? '<div class="cg-search-wrap">' + icons.search +
                          '<input type="text" id="' + gridId + '_search" class="cg-search" autocomplete="off"></div>'
                        : "") +
                    '<div class="cg-buttons" id="' + gridId + '_buttons"></div>' +
                "</div>" +
            "</div>" +
            '<div id="' + gridId + '_container" class="ag-theme-quartz cg-body"></div>';

        const cssSize = function (value) {
            return typeof value === "number" ? value + "px" : value;
        };
        const hasMaxWidth = cfg.maxWidth !== null && cfg.maxWidth !== undefined && cfg.maxWidth !== "none";

        if (cfg.width !== null && cfg.width !== undefined) {
            wrapper.style.width = cssSize(cfg.width);
        }

        if (hasMaxWidth) {
            wrapper.style.maxWidth = cssSize(cfg.maxWidth);
        }

        if (hasMaxWidth || (cfg.width !== null && cfg.width !== undefined && cfg.width !== "100%")) {
            wrapper.style.marginLeft = "auto";
            wrapper.style.marginRight = "auto";
        }

        gridDiv.parentNode.insertBefore(wrapper, gridDiv);

        const container = wrapper.querySelector("#" + gridId + "_container");
        container.id = gridId;
        container.style.width = "100%";

        if (cfg.height && cfg.height !== "auto") {
            container.style.height = typeof cfg.height === "number" ? cfg.height + "px" : cfg.height;
        } else {
            const minHeight = parseFloat(cfg.minHeight) || 190;
            container.classList.add("cg-auto-height");
            container.style.height = minHeight + "px";
        }
        gridDiv.remove();

        const titleEl = document.getElementById(gridId + "_title");
        if (cfg.title) {
            titleEl.textContent = cfg.title;
        } else {
            titleEl.style.display = "none";
        }

        const searchEl = document.getElementById(gridId + "_search");
        if (searchEl) {
            searchEl.placeholder = cfg.searchPlaceholder;
        }

        return {
            wrapper: wrapper,
            gridDiv: container,
            titleEl: titleEl,
            countEl: document.getElementById(gridId + "_rowCount"),
            searchEl: searchEl,
            buttonGroup: document.getElementById(gridId + "_buttons")
        };
    }

    function buildButtons(buttonGroup, cfg, getGridApi) {
        if (!buttonGroup) {
            return;
        }

        buttonGroup.innerHTML = "";

        if (cfg.showExport) {
            const exportBtn = document.createElement("button");
            exportBtn.type = "button";
            exportBtn.className = "cg-btn";
            exportBtn.innerHTML = icons.download + "<span>CSV</span>";
            exportBtn.title = "Export to CSV";
            exportBtn.addEventListener("click", function () {
                const gridApi = getGridApi();
                if (!gridApi) {
                    return;
                }

                if (typeof cfg.onExport === "function") {
                    cfg.onExport(gridApi);
                    return;
                }

                const fileName = cfg.exportFileName || (cfg.gridId + ".csv");
                gridApi.exportDataAsCsv({ fileName: fileName });
            });
            buttonGroup.appendChild(exportBtn);
        }

        (cfg.buttons || []).forEach(function (button) {
            const el = document.createElement("button");
            el.type = "button";
            el.className = button.className || "cg-btn";
            el.id = button.id || "";
            el.title = button.title || "";

            if (button.html) {
                el.innerHTML = button.html;
            } else {
                el.textContent = button.text || "Button";
            }

            if (typeof button.onClick === "function") {
                el.addEventListener("click", function (event) {
                    button.onClick(event, getGridApi());
                });
            }

            buttonGroup.appendChild(el);
        });
    }

    /* =====================================================
     * createCommonGrid
     * =================================================== */
    function createCommonGrid(config) {
        if (!config || !config.gridId) {
            console.error("createCommonGrid: gridId is required.");
            return null;
        }

        if (!window.agGrid || typeof window.agGrid.createGrid !== "function") {
            console.error("createCommonGrid: AG Grid is not available.");
            return null;
        }

        const gridId = config.gridId;
        const cfg = mergeDeep(defaults, config);

        let gridDiv = document.getElementById(gridId);
        if (!gridDiv) {
            console.error('createCommonGrid: element #' + gridId + " was not found.");
            return null;
        }

        // Re-initialising the same id: destroy the old instance and reset the shell.
        const previousApi = window["gridApi_" + gridId];
        if (previousApi && typeof previousApi.destroy === "function") {
            previousApi.destroy();
            delete window["gridApi_" + gridId];
        }

        const existingCard = gridDiv.closest(".cg-card");
        if (existingCard) {
            const placeholder = document.createElement("div");
            placeholder.id = gridId;
            existingCard.replaceWith(placeholder);
            gridDiv = placeholder;
        }

        const shell = buildShell(gridDiv, gridId, cfg);

        let gridApi = null;
        const getGridApi = function () {
            return gridApi;
        };

        buildButtons(shell.buttonGroup, cfg, getGridApi);

        // Server-driven grids (infinite row model) stream one block of rows at a
        // time instead of downloading the whole table up front.
        const infinite = Boolean(cfg.dataSource) || cfg.rowModelType === "infinite";

        const columnDefs = (cfg.showSerialColumn ? [serialColumn] : []).concat(cfg.columnDefs || []);
        const fixedHeight = cfg.height && cfg.height !== "auto";

        function rowTotal(api) {
            if (infinite && typeof api.paginationGetRowCount === "function") {
                const total = api.paginationGetRowCount();
                if (typeof total === "number" && total >= 0) {
                    return total;
                }
            }

            return api.getDisplayedRowCount();
        }

        function updateCount(api) {
            if (shell.countEl) {
                shell.countEl.textContent = formatCount(cfg.countLabel, rowTotal(api));
            }
        }

        function fitHeight(api) {
            if (fixedHeight) {
                return;
            }

            const rowHeight = parseFloat((cfg.gridOptions && cfg.gridOptions.rowHeight) || cfg.rowHeight) || 44;
            const headerHeight = parseFloat((cfg.gridOptions && cfg.gridOptions.headerHeight) || cfg.headerHeight) || 42;
            const minHeight = parseFloat(cfg.minHeight) || 190;
            const maxHeight = parseFloat(cfg.maxHeight) || 620;
            const paginationHeight = parseFloat(cfg.paginationPanelHeight) || 46;
            const hScrollHeight = cfg.gridOptions && cfg.gridOptions.alwaysShowHorizontalScroll ? 16 : 0;
            const rows = Math.max(api.getDisplayedRowCount(), 1);
            const wanted = headerHeight + (rows * rowHeight) + paginationHeight + hScrollHeight + 2;
            const clamped = Math.min(Math.max(wanted, minHeight), maxHeight);
            shell.gridDiv.style.height = clamped + "px";
        }

        const gridOptions = mergeDeep({
            defaultColDef: cfg.defaultColDef,
            columnDefs: columnDefs,
            pagination: true,
            paginationPageSize: cfg.pageSize,
            paginationPageSizeSelector: cfg.pageSizes,
            rowHeight: cfg.rowHeight,
            headerHeight: cfg.headerHeight
        }, cfg.gridOptions);

        if (infinite) {
            gridOptions.rowModelType = "infinite";
            gridOptions.datasource = cfg.dataSource;

            if (cfg.cacheBlockSize) {
                gridOptions.cacheBlockSize = cfg.cacheBlockSize;
            }
        }

        const userModelUpdated = gridOptions.onModelUpdated;
        gridOptions.onModelUpdated = function (params) {
            updateCount(params.api);
            fitHeight(params.api);
            if (typeof userModelUpdated === "function") {
                userModelUpdated(params);
            }
        };

        const userPaginationChanged = gridOptions.onPaginationChanged;
        gridOptions.onPaginationChanged = function (params) {
            fitHeight(params.api);
            if (typeof userPaginationChanged === "function") {
                userPaginationChanged(params);
            }
        };

        gridApi = window.agGrid.createGrid(shell.gridDiv, gridOptions);
        fitHeight(gridApi);

        function setRowData(data) {
            if (!gridApi) {
                return;
            }

            gridApi.setGridOption("rowData", Array.isArray(data) ? data : []);
        }

        if (shell.searchEl) {
            let searchTimer = null;

            shell.searchEl.addEventListener("input", function () {
                const value = this.value;

                // Server-driven grids filter on the server, so debounce the
                // keystrokes and let the page reload the first block.
                if (typeof cfg.onSearch === "function") {
                    window.clearTimeout(searchTimer);
                    searchTimer = window.setTimeout(function () {
                        cfg.onSearch(value);
                    }, 300);
                    return;
                }

                if (gridApi) {
                    gridApi.setGridOption("quickFilterText", value);
                }
            });
        }

        function loadData() {
            if (infinite) {
                if (gridApi) {
                    if (typeof gridApi.refreshInfiniteCache === "function") {
                        gridApi.refreshInfiniteCache();
                    } else if (typeof gridApi.purgeInfiniteCache === "function") {
                        gridApi.purgeInfiniteCache();
                    }
                }

                return Promise.resolve();
            }

            if (typeof cfg.rowData === "function") {
                if (typeof gridApi.showLoadingOverlay === "function") {
                    gridApi.showLoadingOverlay();
                }

                return Promise.resolve()
                    .then(function () {
                        return cfg.rowData();
                    })
                    .then(function (data) {
                        setRowData(data);
                    })
                    .catch(function (error) {
                        console.error("createCommonGrid: failed to load data for #" + gridId, error);
                        if (window.abp && window.abp.notify) {
                            window.abp.notify.error("Failed to load data.");
                        }
                        setRowData([]);
                    })
                    .then(function () {
                        if (typeof gridApi.hideOverlay === "function") {
                            gridApi.hideOverlay();
                        }
                    });
            }

            setRowData(Array.isArray(cfg.rowData) ? cfg.rowData : []);
            return Promise.resolve();
        }

        // Infinite grids start loading from their datasource on creation.
        if (!infinite) {
            loadData();
        }

        const api = {
            gridId: gridId,
            gridApi: gridApi,
            setRowData: setRowData,
            refresh: loadData,
            destroy: function () {
                if (gridApi) {
                    gridApi.destroy();
                }

                delete window["gridApi_" + gridId];
            }
        };

        if (typeof cfg.onGridReady === "function") {
            cfg.onGridReady(api);
        }

        window["gridApi_" + gridId] = api;
        return api;
    }

    /* =====================================================
     * Public API
     * =================================================== */
    window.createCommonGrid = createCommonGrid;

    // Short page-level entry point: initGrid("CustomersGrid", { ... })
    window.initGrid = function (gridId, options) {
        return createCommonGrid(Object.assign({}, options || {}, { gridId: gridId }));
    };

    window.CommonGrid = {
        defaults: defaults,
        configure: function (overrides) {
            assignDeep(defaults, overrides);
            return defaults;
        },
        create: createCommonGrid,
        init: window.initGrid,
        CheckboxSetFilter: CheckboxSetFilter,
        statusBadge: statusBadge,
        colorBadge: colorBadge,
        colorBadgeClass: colorBadgeClass,
        dayDiffFromToday: dayDiffFromToday,
        relativeDayBadge: relativeDayBadge,
        followUpStatusBadge: followUpStatusBadge,
        date: date,
        dateTime: dateTime,
        number: number,
        actionsColumn: actionsColumn,
        escapeHtml: escapeHtml
    };
})(window, document);
