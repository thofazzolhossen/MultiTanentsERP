// Pages hub: accessible module dropdown + instant page search.
(function () {
    const root = document.querySelector('[data-pages-hub]');
    if (!root) return;

    /* ------------------------- Module dropdown ------------------------- */
    const dropdown = root.querySelector('[data-module-switcher]');
    const toggle = root.querySelector('[data-module-toggle]');
    const menu = root.querySelector('.ph-dropdown-menu');
    const options = dropdown
        ? Array.from(dropdown.querySelectorAll('[data-module-option]'))
        : [];
    let menuOpen = false;
    let typeahead = '';
    let typeaheadTimer = 0;

    function focusOption(option) {
        if (option) option.focus();
    }

    function selectedOption() {
        return options.find(function (option) {
            return option.classList.contains('is-selected');
        }) || options[0] || null;
    }

    function setMenuOpen(next, moveFocus) {
        if (!dropdown || !toggle || !menu) return;
        if (menuOpen === next) {
            if (next && moveFocus) focusOption(selectedOption());
            return;
        }

        menuOpen = next;
        menu.hidden = !menuOpen;
        toggle.setAttribute('aria-expanded', menuOpen ? 'true' : 'false');
        dropdown.classList.toggle('is-open', menuOpen);

        if (menuOpen && moveFocus) {
            focusOption(selectedOption());
        }
    }

    function chooseModule(option) {
        const url = option && option.getAttribute('data-module-url');
        if (!url) return;
        setMenuOpen(false, false);
        if (window.pageLoader && typeof window.pageLoader.start === 'function') {
            window.pageLoader.start();
        }
        window.location.assign(url);
    }

    if (dropdown && toggle && menu) {
        toggle.addEventListener('click', function () {
            setMenuOpen(!menuOpen, !menuOpen);
        });

        toggle.addEventListener('keydown', function (event) {
            if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
                event.preventDefault();
                setMenuOpen(true, true);
            } else if (event.key === 'Escape' && menuOpen) {
                event.preventDefault();
                setMenuOpen(false, false);
            }
        });

        options.forEach(function (option) {
            option.addEventListener('click', function () {
                chooseModule(option);
            });
        });

        menu.addEventListener('keydown', function (event) {
            const currentIndex = options.indexOf(document.activeElement);
            if (currentIndex < 0) return;

            let nextIndex = -1;
            if (event.key === 'ArrowDown') nextIndex = (currentIndex + 1) % options.length;
            else if (event.key === 'ArrowUp') nextIndex = (currentIndex - 1 + options.length) % options.length;
            else if (event.key === 'Home') nextIndex = 0;
            else if (event.key === 'End') nextIndex = options.length - 1;
            else if (event.key === 'Escape') {
                event.preventDefault();
                setMenuOpen(false, false);
                toggle.focus();
                return;
            }

            if (nextIndex >= 0) {
                event.preventDefault();
                focusOption(options[nextIndex]);
                return;
            }

            // Type a letter to jump to a module by name.
            if (
                event.key.length === 1 &&
                !event.ctrlKey &&
                !event.metaKey &&
                !event.altKey &&
                /\S/.test(event.key)
            ) {
                const now = Date.now();
                if (now - typeaheadTimer > 700) typeahead = '';
                typeahead += event.key.toLowerCase();
                typeaheadTimer = now;

                const start = event.key.length === 1 && typeahead.length === 1
                    ? (currentIndex + 1) % options.length
                    : currentIndex;
                for (let offset = 0; offset < options.length; offset++) {
                    const option = options[(start + offset) % options.length];
                    const name = (option.querySelector('strong')?.textContent || '').trim().toLowerCase();
                    if (name.startsWith(typeahead)) {
                        event.preventDefault();
                        focusOption(option);
                        break;
                    }
                }
            }
        });

        dropdown.addEventListener('focusout', function (event) {
            if (!menuOpen) return;
            const nextFocus = event.relatedTarget;
            if (!nextFocus) return;
            if (!dropdown.contains(nextFocus)) setMenuOpen(false, false);
        });

        document.addEventListener('pointerdown', function (event) {
            if (menuOpen && !dropdown.contains(event.target)) {
                setMenuOpen(false, false);
            }
        });

        document.addEventListener('keydown', function (event) {
            if (event.key === 'Escape' && menuOpen) {
                setMenuOpen(false, false);
                toggle.focus();
            }
        });
    }

    /* -------------------------- Page search ---------------------------- */
    const search = root.querySelector('[data-pages-search]');
    if (!search) return;

    const searchWrap = root.querySelector('[data-pages-search-wrap]');
    const clearButton = root.querySelector('[data-pages-clear]');
    const resetButtons = Array.from(root.querySelectorAll('[data-pages-reset], [data-pages-empty-reset]'));
    const summary = root.querySelector('[data-pages-summary]');
    const emptyState = root.querySelector('[data-pages-empty]');
    const cards = Array.from(root.querySelectorAll('[data-page-card]')).map(function (card) {
        return {
            element: card,
            haystack: (card.getAttribute('data-search') || '').toLowerCase()
        };
    });
    const subsections = Array.from(root.querySelectorAll('[data-page-subsection]'));
    const sections = Array.from(root.querySelectorAll('[data-page-section]'));
    const total = summary ? Number(summary.getAttribute('data-total') || cards.length) : cards.length;
    const defaultSummary = summary ? summary.getAttribute('data-default-label') || '' : '';

    function applyFilter() {
        const rawTerm = search.value.trim();
        const term = rawTerm.toLowerCase();
        const tokens = term.length > 0 ? term.split(/\s+/) : [];

        let visibleCount = 0;
        cards.forEach(function (card) {
            const matches = tokens.length === 0 || tokens.every(function (token) {
                return card.haystack.indexOf(token) !== -1;
            });
            card.element.hidden = !matches;
            if (matches) visibleCount++;
        });

        subsections.forEach(function (subsection) {
            const hasVisibleCard = subsection.querySelector('[data-page-card]:not([hidden])') !== null;
            subsection.hidden = !hasVisibleCard;
        });

        sections.forEach(function (section) {
            const hasVisibleCard = section.querySelector('[data-page-card]:not([hidden])') !== null;
            section.hidden = !hasVisibleCard;
        });

        if (emptyState) emptyState.hidden = visibleCount > 0;

        if (summary) {
            if (!term) {
                summary.textContent = defaultSummary;
            } else if (visibleCount === 0) {
                summary.textContent = 'No pages match \u201C' + rawTerm + '\u201D';
            } else if (visibleCount === total) {
                summary.textContent = 'All ' + total + ' ' + (total === 1 ? 'page matches ' : 'pages match ') + '\u201C' + rawTerm + '\u201D';
            } else if (visibleCount === 1) {
                summary.textContent = '1 of ' + total + ' pages matches \u201C' + rawTerm + '\u201D';
            } else {
                summary.textContent = visibleCount + ' of ' + total + ' pages match \u201C' + rawTerm + '\u201D';
            }
        }

        const hasTerm = rawTerm.length > 0;
        if (searchWrap) searchWrap.classList.toggle('has-value', hasTerm);
        if (clearButton) clearButton.hidden = !hasTerm;
        resetButtons.forEach(function (button) {
            button.hidden = !hasTerm;
        });
    }

    function clearSearch(focusSearch) {
        search.value = '';
        applyFilter();
        if (focusSearch) search.focus();
    }

    search.addEventListener('input', applyFilter);

    search.addEventListener('keydown', function (event) {
        if (event.key === 'Escape' && search.value.length > 0) {
            event.preventDefault();
            clearSearch(false);
        }
    });

    if (clearButton) {
        clearButton.addEventListener('click', function () {
            clearSearch(true);
        });
    }

    resetButtons.forEach(function (button) {
        button.addEventListener('click', function () {
            clearSearch(true);
        });
    });

    // Press "/" anywhere (outside a form field) to focus the page search.
    document.addEventListener('keydown', function (event) {
        if (event.defaultPrevented || event.key !== '/' || event.ctrlKey || event.metaKey || event.altKey) {
            return;
        }

        const active = document.activeElement;
        const tagName = active && active.tagName ? active.tagName.toLowerCase() : '';
        if (
            tagName === 'input' ||
            tagName === 'textarea' ||
            tagName === 'select' ||
            (active && active.isContentEditable)
        ) {
            return;
        }

        event.preventDefault();
        search.focus();
        search.select();
    });
})();
