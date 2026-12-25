// Pages hub: accessible module dropdown, section tab nav and instant page search.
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

                const start = typeahead.length === 1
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

    /* ------------------ Section navigation + search ------------------- */
    const search = root.querySelector('[data-pages-search]');
    if (!search) return;

    const searchWrap = root.querySelector('[data-pages-search-wrap]');
    const clearButton = root.querySelector('[data-pages-clear]');
    const resetButtons = Array.from(root.querySelectorAll('[data-pages-reset], [data-pages-empty-reset]'));
    const summary = root.querySelector('[data-pages-summary]');
    const emptyState = root.querySelector('[data-pages-empty]');
    const contentTitle = root.querySelector('[data-pages-content-title]');
    const sectionSelect = root.querySelector('[data-pages-section-select]');
    const sectionTabs = Array.from(root.querySelectorAll('[data-section-tab]'));
    const sections = Array.from(root.querySelectorAll('[data-page-section]'));
    const subsections = Array.from(root.querySelectorAll('[data-page-subsection]'));
    const cards = Array.from(root.querySelectorAll('[data-page-card]')).map(function (card) {
        const section = card.closest('[data-page-section]');
        return {
            element: card,
            haystack: (card.getAttribute('data-search') || '').toLowerCase(),
            sectionKey: section ? (section.getAttribute('data-section-key') || '') : ''
        };
    });

    const total = summary ? Number(summary.getAttribute('data-total') || cards.length) : cards.length;
    const defaultSummary = summary ? summary.getAttribute('data-default-label') || '' : '';
    const moduleKey = root.getAttribute('data-selected-module') || 'default';
    const sectionStorageKey = 'mt.pages.section.' + moduleKey;

    let activeSection = '';
    const initiallyActive = sectionTabs.find(function (tab) {
        return tab.classList.contains('is-active');
    });
    if (initiallyActive) {
        activeSection = initiallyActive.getAttribute('data-section-tab') || '';
    } else if (sections.length > 0) {
        activeSection = sections[0].getAttribute('data-section-key') || '';
    }

    try {
        const remembered = window.sessionStorage.getItem(sectionStorageKey);
        if (remembered && sectionTabs.some(function (tab) {
            return (tab.getAttribute('data-section-tab') || '') === remembered;
        })) {
            activeSection = remembered;
        }
    } catch (error) {
        // Storage may be disabled; keep the server-rendered section.
    }

    function rememberSection() {
        try {
            window.sessionStorage.setItem(sectionStorageKey, activeSection);
        } catch (error) {
            // Storage may be disabled; the in-page tab switch still works.
        }
    }

    function syncTabs(searching) {
        sectionTabs.forEach(function (tab) {
            const isActive = !searching && (tab.getAttribute('data-section-tab') || '') === activeSection;
            tab.classList.toggle('is-active', isActive);
            tab.setAttribute('aria-selected', isActive ? 'true' : 'false');
        });
        if (sectionSelect && sectionSelect.value !== activeSection) {
            sectionSelect.value = activeSection;
        }
    }

    function applyState() {
        const rawTerm = search.value.trim();
        const term = rawTerm.toLowerCase();
        const tokens = term.length > 0 ? term.split(/\s+/) : [];
        const searching = tokens.length > 0;

        root.classList.toggle('is-searching', searching);
        syncTabs(searching);

        let visibleCount = 0;
        cards.forEach(function (card) {
            const matches = !searching || tokens.every(function (token) {
                return card.haystack.indexOf(token) !== -1;
            });
            card.element.hidden = !matches;
            if (matches) visibleCount++;
        });

        if (searching) {
            subsections.forEach(function (subsection) {
                subsection.hidden = subsection.querySelector('[data-page-card]:not([hidden])') === null;
            });

            sections.forEach(function (section) {
                section.hidden = section.querySelector('[data-page-card]:not([hidden])') === null;
            });

            if (emptyState) emptyState.hidden = visibleCount > 0;
            if (contentTitle) contentTitle.textContent = 'Search results';

            if (summary) {
                if (visibleCount === 0) {
                    summary.textContent = 'No pages match \u201C' + rawTerm + '\u201D';
                } else if (visibleCount === total) {
                    summary.textContent = 'All ' + total + ' ' + (total === 1 ? 'page matches ' : 'pages match ') + '\u201C' + rawTerm + '\u201D';
                } else if (visibleCount === 1) {
                    summary.textContent = '1 of ' + total + ' pages matches \u201C' + rawTerm + '\u201D';
                } else {
                    summary.textContent = visibleCount + ' of ' + total + ' pages match \u201C' + rawTerm + '\u201D';
                }
            }
        } else {
            if (!sections.some(function (section) {
                return (section.getAttribute('data-section-key') || '') === activeSection;
            })) {
                activeSection = sections.length > 0 ? (sections[0].getAttribute('data-section-key') || '') : '';
            }

            subsections.forEach(function (subsection) {
                subsection.hidden = false;
            });
            cards.forEach(function (card) {
                card.element.hidden = false;
            });

            let activeTitle = '';
            sections.forEach(function (section) {
                const key = section.getAttribute('data-section-key') || '';
                const isActive = key === activeSection;
                section.hidden = !isActive;
                if (isActive) {
                    activeTitle = section.getAttribute('data-section-title') || key;
                }
            });

            if (emptyState) emptyState.hidden = true;
            if (contentTitle) contentTitle.textContent = activeTitle || 'Pages';
            if (summary) summary.textContent = defaultSummary;
            if (sectionSelect) sectionSelect.value = activeSection;
        }

        if (searchWrap) searchWrap.classList.toggle('has-value', rawTerm.length > 0);
        if (clearButton) clearButton.hidden = rawTerm.length === 0;
        resetButtons.forEach(function (button) {
            button.hidden = !searching;
        });
    }

    function activateSection(nextSection, clearSearchValue) {
        if (!nextSection) return;
        activeSection = nextSection;
        if (clearSearchValue) search.value = '';
        rememberSection();
        applyState();
    }

    function clearSearch(focusSearch) {
        search.value = '';
        applyState();
        if (focusSearch) search.focus();
    }

    search.addEventListener('input', applyState);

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

    sectionTabs.forEach(function (tab, index) {
        tab.addEventListener('click', function () {
            activateSection(tab.getAttribute('data-section-tab') || '', true);
        });

        tab.addEventListener('keydown', function (event) {
            let nextIndex = -1;
            if (event.key === 'ArrowDown') nextIndex = (index + 1) % sectionTabs.length;
            else if (event.key === 'ArrowUp') nextIndex = (index - 1 + sectionTabs.length) % sectionTabs.length;
            else if (event.key === 'Home') nextIndex = 0;
            else if (event.key === 'End') nextIndex = sectionTabs.length - 1;

            if (nextIndex < 0) return;
            event.preventDefault();
            const nextTab = sectionTabs[nextIndex];
            if (!nextTab) return;
            nextTab.focus();
            activateSection(nextTab.getAttribute('data-section-tab') || '', true);
        });
    });

    if (sectionSelect) {
        sectionSelect.addEventListener('change', function () {
            activateSection(sectionSelect.value || '', true);
        });
    }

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

    applyState();
})();
