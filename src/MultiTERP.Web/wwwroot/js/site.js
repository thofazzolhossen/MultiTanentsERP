// Smart toast notifications: window.SmartToast.success("Saved.") etc.
(function (window, document) {
    "use strict";

    // Global Font Awesome action icons. Page scripts consume these through
    // `window.AppIcons` so every action button shares the same icon set.
    window.AppIcons = {
        add: '<i class="fa-solid fa-plus" aria-hidden="true"></i>',
        view: '<i class="fa-solid fa-eye" aria-hidden="true"></i>',
        edit: '<i class="fa-solid fa-pen-to-square" aria-hidden="true"></i>',
        trash: '<i class="fa-solid fa-trash-can" aria-hidden="true"></i>',
        deal: '<i class="fa-solid fa-handshake" aria-hidden="true"></i>',
        proposal: '<i class="fa-solid fa-file-lines" aria-hidden="true"></i>',
        quotation: '<i class="fa-solid fa-file-invoice-dollar" aria-hidden="true"></i>',
        pdf: '<i class="fa-solid fa-file-pdf" aria-hidden="true"></i>',
        send: '<i class="fa-solid fa-paper-plane" aria-hidden="true"></i>',
        back: '<i class="fa-solid fa-arrow-left" aria-hidden="true"></i>',
        search: '<i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i>',
        download: '<i class="fa-solid fa-file-csv" aria-hidden="true"></i>',
        save: '<i class="fa-solid fa-floppy-disk" aria-hidden="true"></i>',
        check: '<i class="fa-solid fa-check" aria-hidden="true"></i>',
        close: '<i class="fa-solid fa-xmark" aria-hidden="true"></i>',
        grid: '<i class="fa-solid fa-table-cells-large" aria-hidden="true"></i>',
        history: '<i class="fa-solid fa-clock-rotate-left" aria-hidden="true"></i>',
        upload: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 10.5a.75.75 0 0 1-.75-.75V3.56L5.03 5.78a.75.75 0 0 1-1.06-1.06l3.5-3.5a.75.75 0 0 1 1.06 0l3.5 3.5a.75.75 0 1 1-1.06 1.06L8.75 3.56v6.19a.75.75 0 0 1-.75.75Z"/><path d="M2.5 9.5a.75.75 0 0 1 .75.75v3.25h9.5V10.25a.75.75 0 0 1 1.5 0v3.5a1.25 1.25 0 0 1-1.25 1.25h-10A1.25 1.25 0 0 1 1.75 13.75v-3.5a.75.75 0 0 1 .75-.75Z"/></svg>',

    };

    const icons = {
        success: '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true"><path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13Zm3.03 4.28a.75.75 0 0 1 0 1.06l-3.5 3.5a.75.75 0 0 1-1.06 0l-1.5-1.5a.75.75 0 1 1 1.06-1.06L7 8.69l2.97-2.97a.75.75 0 0 1 1.06 0Z"/></svg>',
        error: '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true"><path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13Zm2.03 4.47a.75.75 0 0 1 0 1.06L9.06 8l.97.97a.75.75 0 1 1-1.06 1.06L8 9.06l-.97.97a.75.75 0 0 1-1.06-1.06L6.94 8l-.97-.97a.75.75 0 0 1 1.06-1.06L8 6.94l.97-.97a.75.75 0 0 1 1.06 0Z"/></svg>',
        warning: '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true"><path d="M7.13 1.84a1 1 0 0 1 1.74 0l6.1 10.6a1 1 0 0 1-.87 1.5H1.9a1 1 0 0 1-.87-1.5l6.1-10.6ZM8 5.5a.75.75 0 0 0-.75.75v3a.75.75 0 0 0 1.5 0v-3A.75.75 0 0 0 8 5.5Zm0 6.25a.9.9 0 1 0 0 1.8.9.9 0 0 0 0-1.8Z"/></svg>',
        info: '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true"><path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM8 6a.9.9 0 1 1 0-1.8A.9.9 0 0 1 8 6Zm-.75 2.25a.75.75 0 0 1 1.5 0v3a.75.75 0 0 1-1.5 0v-3Z"/></svg>'
    };

    const titles = {
        success: "Success",
        error: "Error",
        warning: "Warning",
        info: "Notice"
    };

    function ensureStack() {
        let stack = document.getElementById("smartToastStack");
        if (!stack) {
            stack = document.createElement("div");
            stack.id = "smartToastStack";
            stack.className = "smart-toast-stack";
            stack.setAttribute("aria-live", "polite");
            document.body.appendChild(stack);
        }

        return stack;
    }

    function dismiss(element) {
        if (!element || element.classList.contains("is-leaving")) {
            return;
        }

        if (element._dismissTimer) {
            window.clearTimeout(element._dismissTimer);
        }

        element.classList.remove("is-visible");
        element.classList.add("is-leaving");
        window.setTimeout(function () {
            element.remove();
        }, 220);
    }

    function show(type, message, title) {
        const stack = ensureStack();
        const kind = icons[type] ? type : "info";
        const element = document.createElement("div");
        element.className = "smart-toast smart-toast-" + kind;
        element.setAttribute("role", kind === "error" ? "alert" : "status");

        const icon = document.createElement("span");
        icon.className = "smart-toast-icon";
        icon.innerHTML = icons[kind];

        const body = document.createElement("div");
        body.className = "smart-toast-body";

        const heading = document.createElement("strong");
        heading.textContent = title || titles[kind];

        const text = document.createElement("span");
        text.textContent = message || "";

        const close = document.createElement("button");
        close.type = "button";
        close.className = "smart-toast-close";
        close.setAttribute("aria-label", "Dismiss notification");
        close.innerHTML = "&times;";
        close.addEventListener("click", function () {
            dismiss(element);
        });

        const progress = document.createElement("span");
        progress.className = "smart-toast-progress";

        body.appendChild(heading);
        body.appendChild(text);
        element.appendChild(icon);
        element.appendChild(body);
        element.appendChild(close);
        element.appendChild(progress);

        element.addEventListener("mouseenter", function () {
            if (element._dismissTimer) {
                window.clearTimeout(element._dismissTimer);
            }
            progress.style.animationPlayState = "paused";
        });

        element.addEventListener("mouseleave", function () {
            progress.style.animationPlayState = "running";
            element._dismissTimer = window.setTimeout(function () {
                dismiss(element);
            }, 1600);
        });

        stack.appendChild(element);

        window.requestAnimationFrame(function () {
            element.classList.add("is-visible");
        });

        element._dismissTimer = window.setTimeout(function () {
            dismiss(element);
        }, 4200);

        return element;
    }

    window.SmartToast = {
        success: function (message, title) { return show("success", message, title); },
        error: function (message, title) { return show("error", message, title); },
        warning: function (message, title) { return show("warning", message, title); },
        info: function (message, title) { return show("info", message, title); },
        dismiss: dismiss
    };
})(window, document);

// Select2 integration: any <select data-select2-init> is enhanced globally.
// Note: do NOT name the marker "data-select2" — select2 uses jQuery's
// .data("select2") internally and would pick the empty attribute up and
// throw "(...).destroy is not a function" when re-initialising.
(function (window) {
    "use strict";

    const $ = window.jQuery;
    if (!$ || !$.fn || !$.fn.select2) {
        return;
    }

    function configFor($element, options) {
        const allowClear = String($element.data("allow-clear") || "").toLowerCase() === "true";

        return Object.assign({
            width: "100%",
            placeholder: $element.data("placeholder") || "Select...",
            allowClear: allowClear,
            minimumResultsForSearch: 0
        }, options || {});
    }

    function enhance(element, options) {
        const $element = $(element);
        if (!$element.length || $element.hasClass("select2-hidden-accessible")) {
            return $element;
        }

        return $element.select2(configFor($element, options));
    }

    window.initSelect2 = function (target, options) {
        $(target || "[data-select2-init]").each(function () {
            enhance(this, options);
        });
    };

    window.refreshSelect2 = function (target) {
        $(target || "[data-select2-init]").each(function () {
            const $element = $(this);
            if ($element.hasClass("select2-hidden-accessible")) {
                $element.trigger("change.select2");
            } else {
                enhance(this);
            }
        });
    };

    $(function () {
        window.initSelect2();
    });
})(window);
document.addEventListener('change', function (event) {
    const input = event.target;
    if (!(input instanceof HTMLInputElement)) return;
    if (!input.matches('[data-module-toggle]')) return;

    const moduleKey = input.value;
    const container = input.closest('[data-module]');
    if (!container) return;

    container.querySelectorAll('[data-page-checkbox]').forEach(function (checkbox) {
        checkbox.disabled = !input.checked;
        if (!input.checked) checkbox.checked = false;
    });
});

// Ask before destructive POST forms.
document.addEventListener('submit', function (event) {
    const form = event.target;
    if (!(form instanceof HTMLFormElement)) return;
    if (!form.matches('[data-confirm]')) return;
    const message = form.getAttribute('data-confirm') || 'Are you sure?';
    if (!window.confirm(message)) event.preventDefault();
});

// Show native date inputs as 12-Dec-2026 while keeping the ISO value
// (yyyy-MM-dd) that ASP.NET model binding expects.
(function () {
    const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
                    'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

    function formatDate(value) {
        if (!value) return '';

        const parts = String(value).split('-');
        if (parts.length !== 3) return '';

        const year = parseInt(parts[0], 10);
        const month = parseInt(parts[1], 10);
        const day = parseInt(parts[2], 10);

        if (!year || !month || !day || month < 1 || month > 12) return '';

        return String(day).padStart(2, '0') + '-' + MONTHS[month - 1] + '-' + year;
    }

    function enhanceDateInput(input) {
        if (!input || input.dataset.datepickerReady === 'true') return;
        if (input.type !== 'date') return;

        input.dataset.datepickerReady = 'true';

        const wrap = document.createElement('span');
        wrap.className = 'date-input-wrap';

        const display = document.createElement('span');
        display.className = 'date-input-display';
        display.setAttribute('aria-hidden', 'true');

        const icon = document.createElement('span');
        icon.className = 'date-input-icon';
        icon.innerHTML =
            '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true">' +
            '<path d="M4.5 1a.75.75 0 0 1 .75.75V2h5.5v-.25a.75.75 0 0 1 1.5 0V2h.75A2.25 2.25 0 0 1 15 4.25v9A2.25 2.25 0 0 1 12.75 15h-9.5A2.25 2.25 0 0 1 1 12.75v-9A2.25 2.25 0 0 1 3.25 2h.75v-.25A.75.75 0 0 1 4.5 1ZM2.5 6v6.75c0 .414.336.75.75.75h9.5a.75.75 0 0 0 .75-.75V6h-11Zm11-1.5v-.75a.75.75 0 0 0-.75-.75h-9.5a.75.75 0 0 0-.75.75v.75h11Z"/>' +
            '</svg>';

        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);
        wrap.appendChild(display);
        wrap.appendChild(icon);
        input.classList.add('date-input-native');

        if (input.disabled) wrap.classList.add('is-disabled');

        function sync() {
            const formatted = formatDate(input.value);
            display.textContent = formatted || 'dd-Mmm-yyyy';
            display.classList.toggle('is-placeholder', !formatted);
        }

        input.addEventListener('input', sync);
        input.addEventListener('change', sync);
        input.addEventListener('focus', function () {
            wrap.classList.add('is-focused');
        });
        input.addEventListener('blur', function () {
            wrap.classList.remove('is-focused');
        });

        // The native control is transparent and covers the shell, so a click
        // anywhere on the field opens the browser date picker.
        wrap.addEventListener('click', function () {
            if (input.disabled || input.readOnly) return;

            if (typeof input.showPicker === 'function') {
                try {
                    input.showPicker();
                } catch (error) {
                    input.focus();
                }
            } else {
                input.focus();
            }
        });

        if (input.form) {
            input.form.addEventListener('reset', function () {
                window.setTimeout(sync, 0);
            });
        }

        sync();
    }

    function initDatePickers(root) {
        (root || document).querySelectorAll('input[type="date"]').forEach(enhanceDateInput);
    }

    window.initDatePickers = initDatePickers;

    function startDatePickers() {
        initDatePickers(document);

        if (!window.MutationObserver) return;

        let scanScheduled = false;

        function scheduleScan() {
            if (scanScheduled) return;
            scanScheduled = true;

            window.setTimeout(function () {
                scanScheduled = false;
                initDatePickers(document);
            }, 50);
        }

        const observer = new MutationObserver(scheduleScan);
        observer.observe(document.body, { childList: true, subtree: true });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', startDatePickers);
    } else {
        startDatePickers();
    }
})();

// Left navigation drawer: grouped modules, desktop icon rail, mobile slide-out.
(function () {
    const shell = document.getElementById('appShell');
    const sidebar = document.getElementById('appSidebar');
    if (!shell || !sidebar) return;

    const mobileQuery = window.matchMedia('(max-width: 980px)');
    const toggleButton = shell.querySelector('[data-drawer-toggle]');
    const groups = Array.from(sidebar.querySelectorAll('[data-nav-group]'));
    const subgroups = Array.from(sidebar.querySelectorAll('[data-nav-subgroup]'));
    const STORAGE_COLLAPSED = 'mt.nav.collapsed';
    const STORAGE_OPEN = 'mt.nav.openGroup';
    const STORAGE_SUBGROUP = 'mt.nav.openSubgroup.';

    function isMobile() {
        return mobileQuery.matches;
    }

    function readStore(key) {
        try {
            return window.localStorage.getItem(key);
        } catch (error) {
            return null;
        }
    }

    function writeStore(key, value) {
        try {
            window.localStorage.setItem(key, value);
        } catch (error) {
            // Storage can be blocked; the drawer still works for this visit.
        }
    }

    function setExpanded(group, expanded) {
        group.classList.toggle('is-open', expanded);
        const button = group.querySelector('[data-nav-toggle]');
        if (button) button.setAttribute('aria-expanded', expanded ? 'true' : 'false');
    }

    function openOnly(group) {
        groups.forEach(function (other) {
            setExpanded(other, other === group);
        });
    }

    function setSubgroupExpanded(subgroup, expanded) {
        subgroup.classList.toggle('is-open', expanded);
        const button = subgroup.querySelector('[data-nav-subgroup-toggle]');
        if (button) button.setAttribute('aria-expanded', expanded ? 'true' : 'false');
    }

    function activeGroup() {
        return groups.find(function (group) {
            return group.classList.contains('has-active');
        }) || null;
    }

    function syncToggleState() {
        if (!toggleButton) return;

        if (isMobile()) {
            toggleButton.setAttribute('aria-expanded', shell.classList.contains('drawer-open') ? 'true' : 'false');
        } else {
            toggleButton.setAttribute('aria-expanded', shell.classList.contains('sidebar-collapsed') ? 'false' : 'true');
        }
    }

    function setCollapsed(collapsed) {
        shell.classList.toggle('sidebar-collapsed', collapsed);
        writeStore(STORAGE_COLLAPSED, collapsed ? '1' : '0');
        syncToggleState();
    }

    function openDrawer() {
        shell.classList.add('drawer-open');
        document.body.classList.add('drawer-lock');
        syncToggleState();
    }

    function closeDrawer() {
        shell.classList.remove('drawer-open');
        document.body.classList.remove('drawer-lock');
        syncToggleState();
    }

    // Restore the desktop rail preference.
    if (readStore(STORAGE_COLLAPSED) === '1') {
        shell.classList.add('sidebar-collapsed');
    }

    // Restore the last opened module when the current page is not in a module.
    const storedGroup = readStore(STORAGE_OPEN);
    if (!activeGroup() && storedGroup !== null) {
        const group = groups.find(function (item) {
            return item.getAttribute('data-index') === storedGroup;
        });
        if (group) setExpanded(group, true);
    }

    // Restore collapsible nav subsections (for example Organization Management).
    subgroups.forEach(function (subgroup) {
        const key = subgroup.getAttribute('data-subgroup-key') || '';
        const stored = readStore(STORAGE_SUBGROUP + key);
        const expanded = stored === null ? true : stored === '1';
        setSubgroupExpanded(subgroup, expanded);

        const button = subgroup.querySelector('[data-nav-subgroup-toggle]');
        if (!button) return;

        button.addEventListener('click', function () {
            const next = !subgroup.classList.contains('is-open');
            setSubgroupExpanded(subgroup, next);
            writeStore(STORAGE_SUBGROUP + key, next ? '1' : '0');
        });
    });

    // Keep the active link visible inside the scrollable nav area.
    const nav = sidebar.querySelector('.nav');
    const activeLink = nav ? nav.querySelector('.nav-link.active') : null;
    function revealActive() {
        if (!nav || !activeLink || shell.classList.contains('sidebar-collapsed')) return;
        const navRect = nav.getBoundingClientRect();
        const linkRect = activeLink.getBoundingClientRect();
        if (linkRect.top < navRect.top) {
            nav.scrollTop -= navRect.top - linkRect.top + 8;
        } else if (linkRect.bottom > navRect.bottom) {
            nav.scrollTop += linkRect.bottom - navRect.bottom + 8;
        }
    }
    revealActive();

    groups.forEach(function (group) {
        const button = group.querySelector('[data-nav-toggle]');
        if (!button) return;

        button.addEventListener('click', function () {
            // In the collapsed icon rail, expand the drawer and reveal the module.
            if (!isMobile() && shell.classList.contains('sidebar-collapsed')) {
                setCollapsed(false);
                openOnly(group);
                writeStore(STORAGE_OPEN, group.getAttribute('data-index'));
                setTimeout(revealActive, 240);
                return;
            }

            if (!group.classList.contains('is-open')) {
                openOnly(group);
                writeStore(STORAGE_OPEN, group.getAttribute('data-index'));
            } else {
                setExpanded(group, false);
            }
        });
    });

    // Close the mobile drawer after the user navigates.
    sidebar.querySelectorAll('a[href]').forEach(function (link) {
        link.addEventListener('click', function () {
            if (isMobile()) closeDrawer();
        });
    });

    sidebar.querySelectorAll('[data-drawer-close]').forEach(function (button) {
        button.addEventListener('click', closeDrawer);
    });

    const scrim = shell.querySelector('.drawer-scrim');
    if (scrim) scrim.addEventListener('click', closeDrawer);

    document.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && shell.classList.contains('drawer-open')) {
            closeDrawer();
        }
    });

    if (toggleButton) {
        toggleButton.addEventListener('click', function () {
            if (isMobile()) {
                if (shell.classList.contains('drawer-open')) {
                    closeDrawer();
                } else {
                    openDrawer();
                }
            } else {
                setCollapsed(!shell.classList.contains('sidebar-collapsed'));
            }
        });
    }

    function handleViewportChange() {
        if (!isMobile()) {
            closeDrawer();
        }
        syncToggleState();
    }

    if (typeof mobileQuery.addEventListener === 'function') {
        mobileQuery.addEventListener('change', handleViewportChange);
    } else if (typeof mobileQuery.addListener === 'function') {
        mobileQuery.addListener(handleViewportChange);
    }

    handleViewportChange();
})();

// Day / night theme toggle. The applied theme is initialised in <head>
// so the page does not flash before styles finish loading.
(function () {
    const root = document.documentElement;
    const button = document.getElementById('themeToggle');
    if (!button) return;

    function syncButton() {
        const isDark = root.getAttribute('data-theme') === 'dark';
        const label = isDark ? 'Switch to day mode' : 'Switch to night mode';
        button.title = label;
        button.setAttribute('aria-label', label);
        button.setAttribute('aria-pressed', isDark ? 'true' : 'false');
    }

    button.addEventListener('click', function () {
        const next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
        root.setAttribute('data-theme', next);
        try {
            window.localStorage.setItem('mt.theme', next);
        } catch (error) {
            // Theme still applies for this page even when storage is blocked.
        }
        syncButton();
    });

    syncButton();
})();

// Shared helpers used by every page script.
// Keep one implementation here instead of copying the same helpers into
// each page file: window.App.toast(...), App.ajax(...), App.openModal(...).
(function (window, document) {
    "use strict";

    const $ = window.jQuery;
    const MONTHS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun",
                    "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    function toast(type, message, title) {
        if (window.SmartToast && typeof window.SmartToast[type] === "function") {
            return window.SmartToast[type](message, title);
        }

        return null;
    }

    function antiForgeryToken(container) {
        if (!$) {
            return "";
        }

        if (container) {
            const scoped = $(container).find('input[name="__RequestVerificationToken"]').first();
            if (scoped.length) {
                return scoped.val();
            }
        }

        return $('input[name="__RequestVerificationToken"]').first().val();
    }

    function makeUrl(template, id) {
        return String(template || "").replace("__id__", encodeURIComponent(id));
    }

    function ajax(options) {
        if (!$) {
            throw new Error("App.ajax requires jQuery.");
        }

        return $.ajax($.extend({
            dataType: "json",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        }, options));
    }

    function escapeHtml(value) {
        if (window.CommonGrid && typeof window.CommonGrid.escapeHtml === "function") {
            return window.CommonGrid.escapeHtml(value);
        }

        return String(value === null || value === undefined ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function fillSelect($select, items, placeholder) {
        if (!$select || !$select.length) {
            return;
        }

        $select.empty();
        $select.append($("<option>").val("").text(placeholder));

        (items || []).forEach(function (item) {
            $select.append($("<option>").val(item.id).text(item.name));
        });
    }

    function setText(id, value) {
        const element = typeof id === "string" ? document.getElementById(id) : id;
        if (element) {
            element.textContent = value;
        }
    }

    function parseNumber(value) {
        const number = Number(value);
        return Number.isFinite(number) ? number : 0;
    }

    function round2(value) {
        return Math.round((parseNumber(value) + Number.EPSILON) * 100) / 100;
    }

    function parseAmount(value) {
        const parsed = Number(String(value === null || value === undefined ? "" : value).replace(/,/g, ""));
        return Number.isFinite(parsed) ? round2(Math.max(parsed, 0)) : 0;
    }

    // 1,234.56 - report friendly amount.
    function formatAmount(value) {
        return (Number(value) || 0).toLocaleString(undefined, {
            minimumFractionDigits: 2,
            maximumFractionDigits: 2
        });
    }

    // 1234.56 - plain fixed decimals for form values.
    function formatDecimal(value) {
        return parseNumber(value).toFixed(2);
    }

    function formatQty(value) {
        const text = parseNumber(value).toFixed(2).replace(/\.?0+$/, "");
        return text || "0";
    }

    function money(value, currency, decimals) {
        const amount = parseNumber(value);
        const code = String(currency || "USD").toUpperCase();
        const digits = typeof decimals === "number" ? decimals : 2;

        try {
            return new Intl.NumberFormat("en-US", {
                style: "currency",
                currency: code,
                minimumFractionDigits: digits,
                maximumFractionDigits: digits
            }).format(amount);
        } catch (error) {
            return code + " " + amount.toFixed(digits);
        }
    }

    function pct(value) {
        const number = parseNumber(value);
        const text = number.toFixed(2).replace(/\.?0+$/, "");
        return (text || "0") + "%";
    }

    // 05 Dec 2026 - used by sales documents and invoices.
    function formatDate(value) {
        if (!value) {
            return "-";
        }

        const parts = String(value).slice(0, 10).split("-");
        if (parts.length !== 3) {
            return escapeHtml(value);
        }

        const month = Number(parts[1]);
        if (!month || month < 1 || month > 12) {
            return escapeHtml(value);
        }

        return parts[2] + " " + MONTHS[month - 1] + " " + parts[0];
    }

    function dateOnly(value) {
        if (!value) {
            return "";
        }

        const match = String(value).match(/^(\d{4}-\d{2}-\d{2})/);
        return match ? match[1] : String(value);
    }

    function isoDate(value) {
        return value ? String(value).slice(0, 10) : "";
    }

    function pad2(value) {
        return String(value).padStart(2, "0");
    }

    function localTodayIso() {
        const now = new Date();
        return now.getFullYear() + "-" + pad2(now.getMonth() + 1) + "-" + pad2(now.getDate());
    }

    function number(value) {
        return window.CommonGrid ? window.CommonGrid.number(value) : (value == null ? "-" : String(value));
    }

    function dayDiffFromToday(value) {
        return window.CommonGrid ? window.CommonGrid.dayDiffFromToday(value) : null;
    }

    function date(value) {
        return window.CommonGrid ? window.CommonGrid.date(value) : (value ? String(value).slice(0, 10) : "-");
    }

    function copyText(value, successMessage) {
        const text = String(value || "");

        function fallback() {
            const input = document.createElement("textarea");
            input.value = text;
            input.setAttribute("readonly", "");
            input.style.position = "fixed";
            input.style.opacity = "0";
            document.body.appendChild(input);
            input.select();

            try {
                document.execCommand("copy");
                toast("success", successMessage);
            } catch (error) {
                toast("error", "Copy failed. Select the text and copy it manually.");
            } finally {
                document.body.removeChild(input);
            }
        }

        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text)
                .then(function () {
                    toast("success", successMessage);
                })
                .catch(fallback);
            return;
        }

        fallback();
    }

    function dateTime(value) {
        if (window.CommonGrid && typeof window.CommonGrid.dateTime === "function") {
            return window.CommonGrid.dateTime(value);
        }

        if (!value) {
            return "";
        }

        const parsed = new Date(value);
        return isNaN(parsed.getTime()) ? String(value) : parsed.toLocaleString();
    }

    function initials(name, fallback) {
        const parts = String(name || "").trim().split(/\s+/).filter(Boolean);
        if (parts.length === 0) {
            return fallback || "--";
        }

        return parts.slice(0, 2).map(function (part) {
            return part.charAt(0).toUpperCase();
        }).join("");
    }

    function statusBadge(isActive, activeText, inactiveText) {
        if (window.CommonGrid && typeof window.CommonGrid.statusBadge === "function") {
            return window.CommonGrid.statusBadge(isActive, activeText, inactiveText);
        }

        const active = isActive === true || isActive === 1 || isActive === "true" || isActive === "True";
        return '<span class="badge ' + (active ? "badge-success" : "badge-muted") + '">' +
            escapeHtml(active ? (activeText || "Active") : (inactiveText || "Inactive")) +
            "</span>";
    }

    // Shared icon action column for CRUD grids (edit / delete). Keeps the
    // markup and permission-aware visibility in one place so page scripts do
    // not copy the same DOM builder.
    function actionsColumn(options) {
        const opts = Object.assign({
            headerName: "Actions",
            flex: 0.8,
            minWidth: 120,
            canView: false,
            canUpdate: true,
            canDelete: true,
            onView: null,
            onEdit: null,
            onDelete: null,
            nameGetter: null
        }, options || {});

        const icons = window.AppIcons || { view: "", edit: "", trash: "" };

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

                if (!opts.canView && !opts.canUpdate && !opts.canDelete) {
                    return '<span class="muted">-</span>';
                }

                const record = params.data;
                const name = typeof opts.nameGetter === "function"
                    ? opts.nameGetter(record)
                    : (record.name || "record");
                const wrap = document.createElement("div");
                wrap.className = "cg-row-actions";

                function addButton(kind, label, icon, onClick) {
                    const button = document.createElement("button");
                    button.type = "button";
                    button.className = "icon-btn icon-btn-" + kind;
                    button.title = label + " " + name;
                    button.setAttribute("aria-label", label + " " + name);
                    button.innerHTML = icon;
                    button.addEventListener("click", function () {
                        if (typeof onClick === "function") {
                            onClick(record, params);
                        }
                    });
                    wrap.appendChild(button);
                }

                if (opts.canView) {
                    addButton("view", "View", icons.view, opts.onView);
                }

                if (opts.canUpdate) {
                    addButton("edit", "Edit", icons.edit, opts.onEdit);
                }

                if (opts.canDelete) {
                    addButton("delete", "Delete", icons.trash, opts.onDelete);
                }

                return wrap;
            }
        };
    }

    // Colored tone badge used by sales documents (sd-badge classes).
    function toneBadge(label, tone) {
        const safeTone = ["success", "info", "warning", "danger", "muted"].indexOf(String(tone || "")) >= 0
            ? tone
            : "muted";
        return '<span class="sd-badge is-' + safeTone + '">' + escapeHtml(label) + "</span>";
    }

    function showRequestError(xhr, fallbackMessage) {
        if (xhr && xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
            toast("error", xhr.responseJSON.message);
            return;
        }

        toast("error", fallbackMessage);
    }

    /* -----------------------------------------------------
     * Modals
     * --------------------------------------------------- */
    let lastFocusedElement = null;

    function openModal($modal) {
        if (!$modal || !$modal.length) {
            return;
        }

        lastFocusedElement = document.activeElement;
        $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
        $("body").addClass("modal-open");

        window.setTimeout(function () {
            const $field = $modal.find("input:not([type=hidden]):not([type=radio]), select, textarea").first();
            ($field.length ? $field : $modal.find("button").first()).trigger("focus");
        }, 30);
    }

    function closeModal($modal) {
        const current = $modal || $(".modal.is-open").last();
        if (!current || !current.length) {
            return;
        }

        current.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
        if (!$(".modal.is-open").length) {
            $("body").removeClass("modal-open");
        }

        if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
            lastFocusedElement.focus();
            lastFocusedElement = null;
        }
    }

    /* -----------------------------------------------------
     * Form validation errors
     * --------------------------------------------------- */
    function clearFormErrors(formSelector, errorSelector) {
        if (!$) {
            return;
        }

        const errorTarget = errorSelector || (formSelector ? formSelector + "Error" : null);
        if (errorTarget) {
            $(errorTarget).prop("hidden", true).text("");
        }

        if (formSelector) {
            $(formSelector + " [data-field-error]").text("");
        }
    }

    function showFormErrors(response, formSelector, errorSelector) {
        if (!$) {
            return;
        }

        clearFormErrors(formSelector, errorSelector);

        const errorTarget = errorSelector || (formSelector ? formSelector + "Error" : null);
        if (response && response.message && errorTarget) {
            $(errorTarget).text(response.message).prop("hidden", false);
        }

        let firstInvalid = null;

        if (response && response.errors) {
            Object.keys(response.errors).forEach(function (field) {
                const messages = response.errors[field];
                const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                const $target = $((formSelector || "") + ' [data-field-error="' + field + '"]');

                if ($target.length && text) {
                    $target.text(text);
                    if (!firstInvalid) {
                        firstInvalid = $target.closest(".field").find("input, select, textarea").first();
                    }
                }
            });
        }

        if (firstInvalid && firstInvalid.length && !firstInvalid.prop("disabled")) {
            firstInvalid.trigger("focus");
        }
    }

    // Wire modal close buttons, backdrop clicks and Escape once for all pages.
    function bindModalDismiss() {
        if (!$) {
            return;
        }

        $(document).on("click", "[data-modal-close]", function () {
            closeModal($(this).closest(".modal"));
        });

        $(document).on("mousedown", ".modal", function (event) {
            if (event.target === this) {
                closeModal($(this));
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key !== "Escape") {
                return;
            }

            const $open = $(".modal.is-open").last();
            if ($open.length) {
                closeModal($open);
            }
        });
    }

    window.App = {
        toast: toast,
        token: antiForgeryToken,
        antiForgeryToken: antiForgeryToken,
        makeUrl: makeUrl,
        ajax: ajax,
        escapeHtml: escapeHtml,
        fillSelect: fillSelect,
        setText: setText,
        parseNumber: parseNumber,
        round2: round2,
        parseAmount: parseAmount,
        formatAmount: formatAmount,
        formatDecimal: formatDecimal,
        formatQty: formatQty,
        money: money,
        pct: pct,
        formatDate: formatDate,
        dateOnly: dateOnly,
        isoDate: isoDate,
        pad2: pad2,
        localTodayIso: localTodayIso,
        number: number,
        date: date,
        dateTime: dateTime,
        dayDiffFromToday: dayDiffFromToday,
        initials: initials,
        toneBadge: toneBadge,
        statusBadge: statusBadge,
        actionsColumn: actionsColumn,
        copyText: copyText,
        showRequestError: showRequestError,
        openModal: openModal,
        closeModal: closeModal,
        clearFormErrors: clearFormErrors,
        showFormErrors: showFormErrors
    };

    bindModalDismiss();
})(window, document);

