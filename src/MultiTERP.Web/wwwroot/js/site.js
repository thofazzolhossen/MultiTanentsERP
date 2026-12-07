// Toggle page checkboxes when their module is disabled.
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
    const STORAGE_COLLAPSED = 'mt.nav.collapsed';
    const STORAGE_OPEN = 'mt.nav.openGroup';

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

    groups.forEach(function (group) {
        const button = group.querySelector('[data-nav-toggle]');
        if (!button) return;

        button.addEventListener('click', function () {
            // In the collapsed icon rail, expand the drawer and reveal the module.
            if (!isMobile() && shell.classList.contains('sidebar-collapsed')) {
                setCollapsed(false);
                openOnly(group);
                writeStore(STORAGE_OPEN, group.getAttribute('data-index'));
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

