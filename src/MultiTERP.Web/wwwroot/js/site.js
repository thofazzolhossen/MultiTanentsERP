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

// Select2 integration: every native <select> is enhanced globally by site.js.
// Pages must not wire Select2 themselves. Use data-no-select2 on a rare
// select that genuinely needs the native control.
// Note: do NOT name the marker "data-select2" — select2 uses jQuery's
// .data("select2") internally and would pick the empty attribute up and
// throw "(...).destroy is not a function" when re-initialising.
(function (window, document) {
    "use strict";

    const $ = window.jQuery;
    if (!$ || !$.fn || !$.fn.select2) {
        return;
    }

    const HIDDEN_CLASS = "select2-hidden-accessible";
    const SKIP_SELECTOR = "[data-no-select2], [data-native-select]";

    function shouldEnhance(element) {
        return Boolean(
            element &&
            element.tagName === "SELECT" &&
            !element.matches(SKIP_SELECTOR)
        );
    }

    function configFor($element, options) {
        const allowClearAttr = $element.attr("data-allow-clear");
        const allowClear = allowClearAttr === undefined
            ? false
            : String(allowClearAttr).toLowerCase() === "true";
        const placeholder = $element.data("placeholder")
            || $element.attr("aria-label")
            || "Select...";

        const config = Object.assign({
            width: "100%",
            placeholder: placeholder,
            allowClear: allowClear,
            minimumResultsForSearch: 0
        }, options || {});

        if ($element.is("[data-filter-multi]") && typeof config.templateSelection !== "function") {
            config.templateSelection = function (item) {
                return item && item.id === "__all__" ? "All" : (item ? item.text : "");
            };
        }

        return config;
    }

    function enhance(element, options) {
        const $element = $(element);
        if (!$element.length || !shouldEnhance(element)) {
            return $element;
        }

        if ($element.hasClass(HIDDEN_CLASS)) {
            return $element;
        }

        return $element.select2(configFor($element, options));
    }

    function selectTargets(target) {
        if (!target) {
            return $("select");
        }

        if (typeof target === "string") {
            const $matched = $(target);
            return $matched.filter("select").add($matched.find("select"));
        }

        if (target.jquery) {
            return target.filter("select").add(target.find("select"));
        }

        if (target.nodeType === 1) {
            const $target = $(target);
            return $target.is("select") ? $target : $target.find("select");
        }

        const $target = $(target);
        return $target.filter("select").add($target.find("select"));
    }

    function enhanceTargets(target, options) {
        selectTargets(target).each(function () {
            enhance(this, options);
        });
    }

    function refreshOne(element, options) {
        if (!shouldEnhance(element)) {
            return;
        }

        const $element = $(element);
        if ($element.hasClass(HIDDEN_CLASS)) {
            try {
                $element.select2("destroy");
            } catch (error) {
                // Nothing to destroy; initialise below.
            }
        }

        enhance(element, options);
    }

    function refreshTargets(target, options) {
        selectTargets(target).each(function () {
            refreshOne(this, options);
        });
    }

    window.initSelect2 = function (target, options) {
        enhanceTargets(target, options);
    };

    window.refreshSelect2 = function (target, options) {
        refreshTargets(target, options);
    };

    // Push a programmatic .val() change into the rendered Select2 field
    // without rebuilding the widget (use refreshSelect2 after option changes).
    window.syncSelect2 = function (target) {
        selectTargets(target).each(function () {
            const $element = $(this);
            if ($element.hasClass(HIDDEN_CLASS)) {
                $element.trigger("change.select2");
            }
        });
    };

    $(function () {
        enhanceTargets();
    });

    // Dynamic forms (modals, repeatable rows, AJAX option loads) are enhanced
    // automatically so pages never have to manage Select2 lifecycle manually.
    if (window.MutationObserver && document.documentElement) {
        let queued = false;
        const pendingEnhance = new Set();
        const pendingRefresh = new Set();

        function flush() {
            queued = false;

            pendingRefresh.forEach(function (element) {
                if (document.documentElement.contains(element)) {
                    refreshOne(element);
                }
            });
            pendingRefresh.clear();

            pendingEnhance.forEach(function (element) {
                if (document.documentElement.contains(element)) {
                    enhance(element);
                }
            });
            pendingEnhance.clear();
        }

        function queue() {
            if (queued) {
                return;
            }

            queued = true;
            window.setTimeout(flush, 30);
        }

        function inspect(node, refreshNode) {
            if (!node || node.nodeType !== 1) {
                return;
            }

            if (node.tagName === "SELECT") {
                if (refreshNode) {
                    pendingRefresh.add(node);
                } else {
                    pendingEnhance.add(node);
                }
            }

            if (node.querySelectorAll) {
                node.querySelectorAll("select").forEach(function (select) {
                    if (refreshNode) {
                        pendingRefresh.add(select);
                    } else {
                        pendingEnhance.add(select);
                    }
                });
            }
        }

        new MutationObserver(function (mutations) {
            mutations.forEach(function (mutation) {
                if (mutation.type !== "childList") {
                    return;
                }

                const targetSelect = mutation.target.nodeType === 1
                    ? mutation.target.closest("select")
                    : null;

                if (targetSelect) {
                    const optionsChanged = Array.from(mutation.addedNodes)
                        .concat(Array.from(mutation.removedNodes))
                        .some(function (node) {
                            return node.nodeType === 1 &&
                                (node.tagName === "OPTION" ||
                                 node.tagName === "OPTGROUP" ||
                                 Boolean(node.querySelector && node.querySelector("option")));
                        });

                    if (optionsChanged) {
                        pendingRefresh.add(targetSelect);
                        queue();
                    }
                }

                mutation.addedNodes.forEach(function (node) {
                    inspect(node, false);
                });

                if (pendingEnhance.size > 0 || pendingRefresh.size > 0) {
                    queue();
                }
            });
        }).observe(document.documentElement, { childList: true, subtree: true });
    }
})(window, document);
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

// Custom themed pickers for date, time and datetime-local inputs. The native
// input stays in the form so existing scripts and ASP.NET model binding keep
// working; a visible shell and popover provide the UI.
(function () {
    const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun',
                    'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
    const WEEKDAYS = ['Su', 'Mo', 'Tu', 'We', 'Th', 'Fr', 'Sa'];
    const INPUT_SELECTOR = 'input[type="date"], input[type="time"], input[type="datetime-local"]';
    const CALENDAR_ICON =
        '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true">' +
        '<path d="M4.5 1a.75.75 0 0 1 .75.75V2h5.5v-.25a.75.75 0 0 1 1.5 0V2h.75A2.25 2.25 0 0 1 15 4.25v9A2.25 2.25 0 0 1 12.75 15h-9.5A2.25 2.25 0 0 1 1 12.75v-9A2.25 2.25 0 0 1 3.25 2h.75v-.25A.75.75 0 0 1 4.5 1ZM2.5 6v6.75c0 .414.336.75.75.75h9.5a.75.75 0 0 0 .75-.75V6h-11Zm11-1.5v-.75a.75.75 0 0 0-.75-.75h-9.5a.75.75 0 0 0-.75.75v.75h11Z"/>' +
        '</svg>';
    const CLOCK_ICON =
        '<svg viewBox="0 0 16 16" width="16" height="16" fill="currentColor" aria-hidden="true">' +
        '<path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM8 3a.75.75 0 0 1 .75.75v4.06l2.28 1.31a.75.75 0 1 1-.75 1.3l-2.65-1.53A.75.75 0 0 1 7.25 8.25V3.75A.75.75 0 0 1 8 3Z"/>' +
        '</svg>';
    const CHEVRON_LEFT =
        '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true">' +
        '<path d="M10.53 3.22a.75.75 0 0 0-1.06 0l-4.5 4.5a.75.75 0 0 0 0 1.06l4.5 4.5a.75.75 0 1 0 1.06-1.06L6.81 8l3.72-3.72a.75.75 0 0 0 0-1.06Z"/>' +
        '</svg>';
    const CHEVRON_RIGHT =
        '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true">' +
        '<path d="M5.47 3.22a.75.75 0 0 1 1.06 0l4.5 4.5a.75.75 0 0 1 0 1.06l-4.5 4.5a.75.75 0 1 1-1.06-1.06L9.19 8 5.47 4.28a.75.75 0 0 1 0-1.06Z"/>' +
        '</svg>';

    let activePicker = null;

    function pad2(value) {
        return String(value).padStart(2, '0');
    }

    function isoFromDate(date) {
        return date.getFullYear() + '-' + pad2(date.getMonth() + 1) + '-' + pad2(date.getDate());
    }

    function todayIso() {
        return isoFromDate(new Date());
    }

    function parseIsoDate(value) {
        const match = String(value || '').match(/^(\d{4})-(\d{2})-(\d{2})/);
        if (!match) return null;

        const year = Number(match[1]);
        const month = Number(match[2]);
        const day = Number(match[3]);
        const check = new Date(year, month - 1, day);

        if (check.getFullYear() !== year || check.getMonth() !== month - 1 || check.getDate() !== day) {
            return null;
        }

        return { year: year, month: month, day: day, iso: match[1] + '-' + match[2] + '-' + match[3] };
    }

    function parseTimeValue(value) {
        const match = String(value || '').match(/^(\d{1,2}):(\d{2})(?::(\d{2}))?/);
        if (!match) return null;

        const hours = Number(match[1]);
        const minutes = Number(match[2]);
        const seconds = Number(match[3] || 0);

        if (hours < 0 || hours > 23 || minutes < 0 || minutes > 59 || seconds < 0 || seconds > 59) {
            return null;
        }

        return { hours: hours, minutes: minutes, seconds: seconds };
    }

    function parseDateTimeValue(value) {
        const match = String(value || '').match(/^(\d{4}-\d{2}-\d{2})[T ](\d{2}:\d{2}(?::\d{2})?)/);
        if (!match) return { date: null, time: null };

        return { date: parseIsoDate(match[1]), time: parseTimeValue(match[2]) };
    }

    function formatDateDisplay(value) {
        const date = parseIsoDate(value);
        if (!date) return '';
        return pad2(date.day) + '-' + MONTHS[date.month - 1] + '-' + date.year;
    }

    function formatTimeDisplay(time) {
        if (!time) return '';
        const period = time.hours >= 12 ? 'PM' : 'AM';
        const hour12 = time.hours % 12 || 12;
        return pad2(hour12) + ':' + pad2(time.minutes) + ' ' + period;
    }

    function formatDisplay(kind, value) {
        if (kind === 'date') {
            return formatDateDisplay(value);
        }

        if (kind === 'time') {
            return formatTimeDisplay(parseTimeValue(value));
        }

        if (kind === 'datetime') {
            const parsed = parseDateTimeValue(value);
            const dateText = parsed.date ? formatDateDisplay(parsed.date.iso) : '';
            const timeText = formatTimeDisplay(parsed.time);
            return [dateText, timeText].filter(Boolean).join(', ');
        }

        return '';
    }

    function placeholderFor(kind) {
        if (kind === 'date') return 'dd-Mmm-yyyy';
        if (kind === 'time') return 'hh:mm AM/PM';
        return 'dd-Mmm-yyyy, hh:mm AM/PM';
    }

    function iconFor(kind) {
        return kind === 'time' ? CLOCK_ICON : CALENDAR_ICON;
    }

    function timeValueText(time) {
        return pad2(time.hours) + ':' + pad2(time.minutes);
    }

    function setInputValue(input, value) {
        if (input.value !== value) {
            input.value = value;
            input.dispatchEvent(new Event('input', { bubbles: true }));
            input.dispatchEvent(new Event('change', { bubbles: true }));
        } else if (typeof input._dtSync === 'function') {
            input._dtSync();
        }
    }

    function enhanceDateInput(input) {
        if (!input || input.dataset.datepickerReady === 'true') return;
        const kind = input.type === 'datetime-local' ? 'datetime' : input.type;
        if (kind !== 'date' && kind !== 'time' && kind !== 'datetime') return;

        input.dataset.datepickerReady = 'true';
        input.dataset.pickerKind = kind;

        const wrap = document.createElement('span');
        wrap.className = 'date-input-wrap picker-input-wrap is-' + kind;
        wrap.dataset.pickerKind = kind;

        const display = document.createElement('span');
        display.className = 'date-input-display';
        display.setAttribute('aria-hidden', 'true');

        const icon = document.createElement('span');
        icon.className = 'date-input-icon';
        icon.innerHTML = iconFor(kind);

        input.parentNode.insertBefore(wrap, input);
        wrap.appendChild(input);
        wrap.appendChild(display);
        wrap.appendChild(icon);
        input.classList.add('date-input-native');
        input.classList.add('picker-input-native');

        function sync() {
            const formatted = formatDisplay(kind, input.value);
            display.textContent = formatted || placeholderFor(kind);
            display.classList.toggle('is-placeholder', !formatted);
            wrap.classList.toggle('is-disabled', input.disabled);
            wrap.classList.toggle('is-readonly', input.readOnly);
        }

        input._dtSync = sync;

        // jQuery.val() and plain `.value = ...` bypass input/change events. Keep
        // the visible shell in sync when scripts populate edit forms.
        try {
            const descriptor = Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value');
            if (descriptor && descriptor.get && descriptor.set) {
                Object.defineProperty(input, 'value', {
                    configurable: true,
                    enumerable: descriptor.enumerable,
                    get: function () {
                        return descriptor.get.call(this);
                    },
                    set: function (value) {
                        descriptor.set.call(this, value);
                        sync();
                    }
                });
            }
        } catch (error) {
            // Older engines: the input/change listeners and refreshDatePickers still work.
        }

        input.addEventListener('input', sync);
        input.addEventListener('change', sync);
        input.addEventListener('focus', function () {
            sync();
            wrap.classList.add('is-focused');
        });
        input.addEventListener('blur', function () {
            wrap.classList.remove('is-focused');
        });

        // The native control is transparent and covers the shell, so a click
        // anywhere on the field opens the themed picker instead of the browser UI.
        input.addEventListener('click', function (event) {
            event.preventDefault();
            event.stopPropagation();
            if (input.disabled || input.readOnly) return;
            togglePicker(input, wrap);
        });

        input.addEventListener('keydown', function (event) {
            if (input.disabled || input.readOnly) {
                if (event.key === 'Escape' && activePicker && activePicker.input === input) {
                    closePicker(true);
                }
                return;
            }

            if (event.key === 'Tab') {
                if (activePicker && activePicker.input === input) closePicker(false);
                return;
            }

            if (event.key === 'Escape') {
                if (activePicker && activePicker.input === input) {
                    event.preventDefault();
                    closePicker(true);
                }
                return;
            }

            if (event.key === 'Enter' || event.key === ' ' || event.key === 'ArrowDown' || event.key === 'ArrowUp' || event.key === 'F4') {
                event.preventDefault();
                openPicker(input, wrap);
                return;
            }

            if (event.key === 'Backspace' || event.key === 'Delete') {
                event.preventDefault();
                setInputValue(input, '');
                return;
            }

            if (event.key.length === 1 && !event.ctrlKey && !event.metaKey && !event.altKey) {
                event.preventDefault();
            }
        });

        if (input.form) {
            input.form.addEventListener('reset', function () {
                window.setTimeout(function () {
                    sync();
                    if (activePicker && activePicker.input === input) closePicker(false);
                }, 0);
            });
        }

        sync();
    }

    function createPickerState(input, wrap) {
        const kind = input.dataset.pickerKind || (input.type === 'datetime-local' ? 'datetime' : input.type);
        const now = new Date();
        const state = {
            input: input,
            wrap: wrap,
            kind: kind,
            popover: null,
            selected: null,
            viewYear: now.getFullYear(),
            viewMonth: now.getMonth(),
            time: { hours: now.getHours(), minutes: now.getMinutes() },
            minDate: parseIsoDate(String(input.min || '').slice(0, 10)),
            maxDate: parseIsoDate(String(input.max || '').slice(0, 10))
        };

        state.minDate = state.minDate ? state.minDate.iso : null;
        state.maxDate = state.maxDate ? state.maxDate.iso : null;

        if (kind === 'date' || kind === 'datetime') {
            const parsedDate = kind === 'date'
                ? parseIsoDate(input.value)
                : parseDateTimeValue(input.value).date;
            if (parsedDate) {
                state.selected = parsedDate.iso;
                state.viewYear = parsedDate.year;
                state.viewMonth = parsedDate.month - 1;
            }
        }

        if (kind === 'time' || kind === 'datetime') {
            const parsedTime = kind === 'time'
                ? parseTimeValue(input.value)
                : parseDateTimeValue(input.value).time;
            if (parsedTime) {
                state.time = { hours: parsedTime.hours, minutes: parsedTime.minutes };
            }
        }

        return state;
    }

    function calendarDaysMarkup(state) {
        const first = new Date(state.viewYear, state.viewMonth, 1);
        const start = new Date(state.viewYear, state.viewMonth, 1 - first.getDay());
        const today = todayIso();
        let html = '';

        for (let index = 0; index < 42; index++) {
            const date = new Date(start.getFullYear(), start.getMonth(), start.getDate() + index);
            const iso = isoFromDate(date);
            const outside = date.getMonth() !== state.viewMonth;
            const disabled = (state.minDate && iso < state.minDate) || (state.maxDate && iso > state.maxDate);
            const classes = ['mt-picker-day'];
            if (outside) classes.push('is-outside');
            if (iso === today) classes.push('is-today');
            if (iso === state.selected) classes.push('is-selected');

            html += '<button type="button" class="' + classes.join(' ') + '" data-day="' + iso + '"' +
                (disabled ? ' disabled' : '') +
                (iso === state.selected ? ' aria-pressed="true"' : '') +
                ' aria-label="' + iso + '">' + date.getDate() + '</button>';
        }

        return html;
    }

    function calendarMarkup(state) {
        let monthOptions = '';
        for (let month = 0; month < 12; month++) {
            monthOptions += '<option value="' + month + '"' +
                (month === state.viewMonth ? ' selected' : '') + '>' + MONTHS[month] + '</option>';
        }

        let yearOptions = '';
        const firstYear = Math.min(1900, state.viewYear);
        const lastYear = Math.max(2100, state.viewYear);
        for (let year = firstYear; year <= lastYear; year++) {
            yearOptions += '<option value="' + year + '"' +
                (year === state.viewYear ? ' selected' : '') + '>' + year + '</option>';
        }

        let weekdays = '';
        WEEKDAYS.forEach(function (day) {
            weekdays += '<span>' + day + '</span>';
        });

        return '<div class="mt-picker-cal">' +
            '<div class="mt-picker-head">' +
                '<button type="button" class="mt-picker-nav" data-action="prev-month" aria-label="Previous month">' + CHEVRON_LEFT + '</button>' +
                '<div class="mt-picker-title">' +
                    '<select class="mt-picker-select mt-picker-month" data-role="month" data-no-select2 aria-label="Month">' + monthOptions + '</select>' +
                    '<select class="mt-picker-select mt-picker-year" data-role="year" data-no-select2 aria-label="Year">' + yearOptions + '</select>' +
                '</div>' +
                '<button type="button" class="mt-picker-nav" data-action="next-month" aria-label="Next month">' + CHEVRON_RIGHT + '</button>' +
            '</div>' +
            '<div class="mt-picker-weekdays">' + weekdays + '</div>' +
            '<div class="mt-picker-days" role="grid">' + calendarDaysMarkup(state) + '</div>' +
        '</div>';
    }

    function timeMarkup(state) {
        const hour12 = state.time.hours % 12 || 12;
        const period = state.time.hours >= 12 ? 'PM' : 'AM';

        let hourOptions = '';
        for (let hour = 1; hour <= 12; hour++) {
            hourOptions += '<option value="' + hour + '"' +
                (hour === hour12 ? ' selected' : '') + '>' + pad2(hour) + '</option>';
        }

        let minuteOptions = '';
        for (let minute = 0; minute < 60; minute++) {
            minuteOptions += '<option value="' + minute + '"' +
                (minute === state.time.minutes ? ' selected' : '') + '>' + pad2(minute) + '</option>';
        }

        return '<div class="mt-picker-time">' +
            '<div class="mt-picker-time-fields">' +
                '<label class="mt-picker-time-field"><span>Hour</span>' +
                    '<select data-role="hour" data-no-select2 aria-label="Hour">' + hourOptions + '</select>' +
                '</label>' +
                '<span class="mt-picker-colon" aria-hidden="true">:</span>' +
                '<label class="mt-picker-time-field"><span>Minute</span>' +
                    '<select data-role="minute" data-no-select2 aria-label="Minute">' + minuteOptions + '</select>' +
                '</label>' +
                '<label class="mt-picker-time-field"><span>Period</span>' +
                    '<select data-role="period" data-no-select2 aria-label="AM or PM">' +
                        '<option value="AM"' + (period === 'AM' ? ' selected' : '') + '>AM</option>' +
                        '<option value="PM"' + (period === 'PM' ? ' selected' : '') + '>PM</option>' +
                    '</select>' +
                '</label>' +
            '</div>' +
        '</div>';
    }

    function footerMarkup(kind) {
        let left = '';
        if (kind === 'date') {
            left = '<button type="button" class="mt-picker-action" data-action="today">Today</button>';
        } else {
            left = '<button type="button" class="mt-picker-action" data-action="now">Now</button>';
        }

        const done = kind === 'date'
            ? ''
            : '<button type="button" class="mt-picker-action is-primary" data-action="done">Done</button>';

        return '<div class="mt-picker-foot">' +
            left +
            '<span class="mt-picker-spacer"></span>' +
            '<button type="button" class="mt-picker-action" data-action="clear">Clear</button>' +
            done +
        '</div>';
    }

    function refreshCalendar(state) {
        if (!state || !state.popover) return;

        const monthSelect = state.popover.querySelector('[data-role="month"]');
        const yearSelect = state.popover.querySelector('[data-role="year"]');
        const days = state.popover.querySelector('.mt-picker-days');

        if (monthSelect) monthSelect.value = String(state.viewMonth);
        if (yearSelect) yearSelect.value = String(state.viewYear);
        if (days) days.innerHTML = calendarDaysMarkup(state);
    }

    function readTimeFromSelects(state) {
        const hourSelect = state.popover.querySelector('[data-role="hour"]');
        const minuteSelect = state.popover.querySelector('[data-role="minute"]');
        const periodSelect = state.popover.querySelector('[data-role="period"]');
        if (!hourSelect || !minuteSelect || !periodSelect) return;

        let hours = Number(hourSelect.value) % 12;
        if (periodSelect.value === 'PM') hours += 12;

        state.time = {
            hours: hours,
            minutes: Number(minuteSelect.value)
        };
    }

    function applyTimeSelection(state) {
        if (state.kind === 'time') {
            setInputValue(state.input, timeValueText(state.time));
            return;
        }

        if (state.kind === 'datetime') {
            const dateIso = state.selected || todayIso();
            state.selected = dateIso;
            setInputValue(state.input, dateIso + 'T' + timeValueText(state.time));
            refreshCalendar(state);
        }
    }

    function bindPopoverEvents(state) {
        const popover = state.popover;

        popover.addEventListener('click', function (event) {
            const target = event.target instanceof Element ? event.target : null;
            if (!target) return;

            const dayButton = target.closest('[data-day]');
            if (dayButton && !dayButton.disabled) {
                const selected = dayButton.dataset.day;
                state.selected = selected;

                if (state.kind === 'date') {
                    setInputValue(state.input, selected);
                    closePicker(true);
                    return;
                }

                const parsed = parseIsoDate(selected);
                if (parsed) {
                    state.viewYear = parsed.year;
                    state.viewMonth = parsed.month - 1;
                }

                setInputValue(state.input, selected + 'T' + timeValueText(state.time));
                refreshCalendar(state);
                return;
            }

            const actionButton = target.closest('[data-action]');
            if (!actionButton) return;

            const action = actionButton.dataset.action;
            if (action === 'prev-month' || action === 'next-month') {
                state.viewMonth += action === 'next-month' ? 1 : -1;
                if (state.viewMonth < 0) {
                    state.viewMonth = 11;
                    state.viewYear -= 1;
                } else if (state.viewMonth > 11) {
                    state.viewMonth = 0;
                    state.viewYear += 1;
                }
                refreshCalendar(state);
                return;
            }

            if (action === 'today') {
                setInputValue(state.input, todayIso());
                closePicker(true);
                return;
            }

            if (action === 'now') {
                const now = new Date();
                const timeText = pad2(now.getHours()) + ':' + pad2(now.getMinutes());
                if (state.kind === 'time') {
                    setInputValue(state.input, timeText);
                } else {
                    setInputValue(state.input, isoFromDate(now) + 'T' + timeText);
                }
                closePicker(true);
                return;
            }

            if (action === 'clear') {
                setInputValue(state.input, '');
                closePicker(true);
                return;
            }

            if (action === 'done') {
                closePicker(true);
            }
        });

        popover.addEventListener('change', function (event) {
            const target = event.target instanceof Element ? event.target : null;
            if (!target) return;

            const select = target.closest('select[data-role]');
            if (!select) return;

            const role = select.dataset.role;
            if (role === 'month') {
                state.viewMonth = Number(select.value);
                refreshCalendar(state);
            } else if (role === 'year') {
                state.viewYear = Number(select.value);
                refreshCalendar(state);
            } else if (role === 'hour' || role === 'minute' || role === 'period') {
                readTimeFromSelects(state);
                applyTimeSelection(state);
            }
        });
    }

    function positionPicker(state) {
        const rect = state.wrap.getBoundingClientRect();
        const popover = state.popover;
        const viewportWidth = document.documentElement.clientWidth || window.innerWidth;
        const viewportHeight = document.documentElement.clientHeight || window.innerHeight;
        const popRect = popover.getBoundingClientRect();
        const gap = 8;

        let left = rect.left;
        if (left + popRect.width > viewportWidth - 12) {
            left = viewportWidth - popRect.width - 12;
        }
        if (left < 12) left = 12;

        let top = rect.bottom + gap;
        if (top + popRect.height > viewportHeight - 12) {
            const above = rect.top - popRect.height - gap;
            top = above >= 12 ? above : Math.max(12, viewportHeight - popRect.height - 12);
        }

        popover.style.left = Math.round(left) + 'px';
        popover.style.top = Math.round(top) + 'px';
        popover.style.visibility = 'visible';
    }

    function closePicker(focusInput) {
        if (!activePicker) return;

        const current = activePicker;
        activePicker = null;

        if (current.popover && current.popover.parentNode) {
            current.popover.parentNode.removeChild(current.popover);
        }
        if (current.wrap) {
            current.wrap.classList.remove('is-open');
        }

        if (focusInput && current.input && document.contains(current.input)) {
            try {
                current.input.focus({ preventScroll: true });
            } catch (error) {
                current.input.focus();
            }
        }
    }

    function openPicker(input, wrap) {
        if (activePicker && activePicker.input === input) {
            closePicker(true);
            return;
        }

        if (activePicker) closePicker(false);

        const state = createPickerState(input, wrap);
        const popover = document.createElement('div');
        popover.className = 'mt-picker is-' + state.kind;
        popover.setAttribute('role', 'dialog');
        popover.setAttribute('aria-label', state.kind === 'date'
            ? 'Choose date'
            : (state.kind === 'time' ? 'Choose time' : 'Choose date and time'));
        popover.style.visibility = 'hidden';

        let html = '';
        if (state.kind === 'date' || state.kind === 'datetime') {
            html += calendarMarkup(state);
        }
        if (state.kind === 'time' || state.kind === 'datetime') {
            html += timeMarkup(state);
        }
        html += footerMarkup(state.kind);
        popover.innerHTML = html;

        state.popover = popover;
        bindPopoverEvents(state);
        document.body.appendChild(popover);

        activePicker = state;
        wrap.classList.add('is-open');
        positionPicker(state);

        try {
            input.focus({ preventScroll: true });
        } catch (error) {
            input.focus();
        }
    }

    function togglePicker(input, wrap) {
        if (activePicker && activePicker.input === input) {
            closePicker(true);
        } else {
            openPicker(input, wrap);
        }
    }

    function scanPickers(root, syncExisting) {
        const scope = root || document;
        const inputs = [];

        if (scope instanceof HTMLInputElement && scope.matches(INPUT_SELECTOR)) {
            inputs.push(scope);
        }
        if (scope.querySelectorAll) {
            scope.querySelectorAll(INPUT_SELECTOR).forEach(function (input) {
                inputs.push(input);
            });
        }

        inputs.forEach(function (input) {
            if (input.dataset.datepickerReady === 'true') {
                if (syncExisting && typeof input._dtSync === 'function') {
                    input._dtSync();
                }
            } else {
                enhanceDateInput(input);
            }
        });
    }

    function initDatePickers(root) {
        scanPickers(root, false);
    }

    function refreshDatePickers(root) {
        scanPickers(root, true);
    }

    window.initDatePickers = initDatePickers;
    window.refreshDatePickers = refreshDatePickers;

    document.addEventListener('pointerdown', function (event) {
        if (!activePicker) return;
        const state = activePicker;
        if (state.popover.contains(event.target) || state.wrap.contains(event.target)) return;
        closePicker(false);
    }, true);

    document.addEventListener('keydown', function (event) {
        if (!activePicker) return;

        if (event.key === 'Escape') {
            event.preventDefault();
            closePicker(true);
            return;
        }

        if (event.key === 'Tab') {
            closePicker(false);
        }
    });

    window.addEventListener('resize', function () {
        closePicker(false);
    });

    window.addEventListener('scroll', function (event) {
        if (!activePicker) return;
        if (event.target instanceof Element && activePicker.popover.contains(event.target)) return;
        closePicker(false);
    }, true);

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
    const sections = Array.from(sidebar.querySelectorAll('[data-nav-section]'));
    const tabs = Array.from(sidebar.querySelectorAll('[data-nav-tab]'));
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

    function setSectionExpanded(section, expanded) {
        section.classList.toggle('is-open', expanded);
        const button = section.querySelector('[data-nav-section-toggle]');
        if (button) button.setAttribute('aria-expanded', expanded ? 'true' : 'false');
    }

    function setTabActive(container, activeButton) {
        container.querySelectorAll('[data-nav-tab]').forEach(function (button) {
            const active = button === activeButton;
            button.classList.toggle('is-active', active);
            button.setAttribute('aria-selected', active ? 'true' : 'false');
            const panelId = button.getAttribute('aria-controls');
            const panel = panelId ? document.getElementById(panelId) : null;
            if (!panel) return;
            panel.classList.toggle('is-active', active);
            if (active) {
                panel.removeAttribute('hidden');
            } else {
                panel.setAttribute('hidden', '');
            }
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

    // Sections behave like a compact accordion: opening one closes the others
    // in the same module so long modules never flood the sidebar.
    sections.forEach(function (section) {
        const button = section.querySelector('[data-nav-section-toggle]');
        if (!button) return;

        button.addEventListener('click', function () {
            const expanded = !section.classList.contains('is-open');
            const moduleGroup = section.closest('[data-nav-group]');
            if (moduleGroup) {
                moduleGroup.querySelectorAll('[data-nav-section]').forEach(function (other) {
                    if (other !== section) setSectionExpanded(other, false);
                });
            }
            setSectionExpanded(section, expanded);
        });
    });

    // Subsections are rendered as compact tabs; only the selected group of
    // pages is visible, keeping each section short.
    tabs.forEach(function (button) {
        button.addEventListener('click', function () {
            const container = button.closest('[data-nav-tabs]');
            if (container) setTabActive(container, button);
        });
    });

    sidebar.querySelectorAll('[role="tablist"]').forEach(function (list) {
        const buttons = Array.from(list.querySelectorAll('[data-nav-tab]'));
        list.addEventListener('keydown', function (event) {
            const index = buttons.indexOf(document.activeElement);
            if (index < 0) return;
            let next = -1;
            if (event.key === 'ArrowRight' || event.key === 'ArrowDown') next = (index + 1) % buttons.length;
            else if (event.key === 'ArrowLeft' || event.key === 'ArrowUp') next = (index - 1 + buttons.length) % buttons.length;
            else if (event.key === 'Home') next = 0;
            else if (event.key === 'End') next = buttons.length - 1;
            if (next < 0) return;
            event.preventDefault();
            buttons[next].focus();
            const container = buttons[next].closest('[data-nav-tabs]');
            if (container) setTabActive(container, buttons[next]);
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

        if (typeof window.refreshSelect2 === "function") {
            window.refreshSelect2($select);
        }
    }

    function setText(target, value, fallback) {
        let element = null;

        if (typeof target === "string") {
            element = document.getElementById(target);
            if (!element && /[#.\[\]:>]/.test(target)) {
                try {
                    element = document.querySelector(target);
                } catch (error) {
                    element = null;
                }
            }
        } else {
            element = target;
        }

        if (!element) {
            return;
        }

        const empty = value === null || value === undefined || value === "";
        element.textContent = empty
            ? (fallback === undefined ? "" : fallback)
            : value;
    }

    // Escape a value for HTML, showing "-" for empty values.
    function display(value, fallback) {
        if (value === null || value === undefined || value === "") {
            return fallback === undefined ? "-" : fallback;
        }

        return escapeHtml(String(value));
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

    // Formatted date for read-only cards, with a dash for empty values.
    function dateValue(value) {
        return value ? formatDate(isoDate(value)) : "-";
    }

    function parseDate(value) {
        if (!value) {
            return null;
        }

        const parsed = new Date(value);
        return isNaN(parsed.getTime()) ? null : parsed;
    }

    // HH:mm value for <input type="time"> binding.
    function timeValue(value) {
        return value ? String(value).slice(0, 5) : "";
    }

    function formatBytes(value) {
        const size = Number(value) || 0;
        if (size <= 0) {
            return "0 B";
        }
        if (size < 1024) {
            return size + " B";
        }
        if (size < 1024 * 1024) {
            return (size / 1024).toFixed(1) + " KB";
        }
        if (size < 1024 * 1024 * 1024) {
            return (size / (1024 * 1024)).toFixed(1) + " MB";
        }
        return (size / (1024 * 1024 * 1024)).toFixed(1) + " GB";
    }

    // 12-hour clock label (10:05 AM) used by chat and activity feeds.
    function formatTime(value) {
        const parsed = parseDate(value);
        if (!parsed) {
            return "";
        }

        let hours = parsed.getHours();
        const minutes = pad2(parsed.getMinutes());
        const suffix = hours >= 12 ? "PM" : "AM";
        hours = hours % 12 || 12;
        return hours + ":" + minutes + " " + suffix;
    }

    function truncate(value, maxLength) {
        const text = String(value || "");
        const limit = Number(maxLength) || 0;
        if (limit <= 0 || text.length <= limit) {
            return text;
        }

        return text.slice(0, Math.max(1, limit - 1)) + "\u2026";
    }

    function formatNumber(value) {
        return parseNumber(value).toLocaleString("en-US", { maximumFractionDigits: 1 });
    }

    function formatPct(value) {
        return parseNumber(value).toFixed(1) + "%";
    }

    function formatCompactMoney(value) {
        const number = parseNumber(value);
        const absolute = Math.abs(number);
        const sign = number < 0 ? "-" : "";

        if (absolute >= 1000000000) {
            return sign + "$" + (absolute / 1000000000).toLocaleString("en-US", { maximumFractionDigits: 2 }) + "B";
        }
        if (absolute >= 1000000) {
            return sign + "$" + (absolute / 1000000).toLocaleString("en-US", { maximumFractionDigits: 2 }) + "M";
        }
        if (absolute >= 1000) {
            return sign + "$" + (absolute / 1000).toLocaleString("en-US", { maximumFractionDigits: 1 }) + "K";
        }

        return money(number, "USD", 0);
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

    function colorBadge(value) {
        if (window.CommonGrid && typeof window.CommonGrid.colorBadge === "function") {
            return window.CommonGrid.colorBadge(value);
        }

        return value ? escapeHtml(value) : "";
    }

    function colorBadgeClass(value) {
        return window.CommonGrid && typeof window.CommonGrid.colorBadgeClass === "function"
            ? window.CommonGrid.colorBadgeClass(value)
            : "badge-tenant";
    }

    function relativeDayBadge(value, converted) {
        return window.CommonGrid ? window.CommonGrid.relativeDayBadge(value, converted) : escapeHtml(value || "-");
    }

    function followUpStatusBadge(value, converted) {
        return window.CommonGrid ? window.CommonGrid.followUpStatusBadge(value, converted) : escapeHtml(value || "-");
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

    function boolBadge(value, yesLabel, noLabel) {
        return value
            ? toneBadge(yesLabel || "Yes", "success")
            : toneBadge(noLabel || "No", "muted");
    }

    // Colored badge for a status label using a page-supplied tone map.
    function labelBadge(value, tones, fallbackTone) {
        const label = value === null || value === undefined || value === ""
            ? "-"
            : String(value);
        const map = tones || {};
        const tone = map[label] || fallbackTone || "muted";
        return toneBadge(label, tone);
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

        if (typeof window.refreshDatePickers === "function") {
            window.refreshDatePickers($modal[0]);
        }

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

    function showFormErrors(response, formSelector, errorSelector, options) {
        if (!$) {
            return;
        }

        const opts = options || {};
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
                const key = typeof opts.fieldKey === "function" ? opts.fieldKey(field) : field;
                const $target = $((formSelector || "") + ' [data-field-error="' + key + '"]');

                if ($target.length && text) {
                    if (opts.append && $target.text()) {
                        $target.text($target.text() + " " + text);
                    } else {
                        $target.text(text);
                    }

                    if (!firstInvalid) {
                        if (typeof opts.focusForKey === "function") {
                            const custom = opts.focusForKey(key);
                            if (custom && custom.length) {
                                firstInvalid = custom;
                            }
                        }

                        if (!firstInvalid) {
                            const $input = $target.closest(".field").find("input, select, textarea").first();
                            firstInvalid = $input.length ? $input : $target;
                        }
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
        dateValue: dateValue,
        isoDate: isoDate,
        pad2: pad2,
        pad: pad2,
        localTodayIso: localTodayIso,
        parseDate: parseDate,
        timeValue: timeValue,
        formatTime: formatTime,
        formatBytes: formatBytes,
        truncate: truncate,
        formatNumber: formatNumber,
        formatPct: formatPct,
        formatCompactMoney: formatCompactMoney,
        display: display,
        number: number,
        date: date,
        dateTime: dateTime,
        dayDiffFromToday: dayDiffFromToday,
        colorBadge: colorBadge,
        colorBadgeClass: colorBadgeClass,
        relativeDayBadge: relativeDayBadge,
        followUpStatusBadge: followUpStatusBadge,
        initials: initials,
        toneBadge: toneBadge,
        boolBadge: boolBadge,
        labelBadge: labelBadge,
        statusBadge: statusBadge,
        initSelect2: window.initSelect2,
        refreshSelect2: window.refreshSelect2,
        syncSelect2: window.syncSelect2,
        initDatePickers: window.initDatePickers,
        refreshDatePickers: window.refreshDatePickers,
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

