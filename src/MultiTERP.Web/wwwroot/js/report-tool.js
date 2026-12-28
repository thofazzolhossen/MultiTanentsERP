/* =========================================================
 * MultiTERP global report download tool
 * ---------------------------------------------------------
 * Any page (any module) can opt in with one call:
 *
 *   App.report.register({
 *       key: "HRM.SalarySheet",
 *       title: "Salary Sheet",
 *       filters: function () { return { payYear: 2026, payMonth: 12 }; }
 *   });
 *
 * The top-bar Print dropdown then calls /Reports/Download with the registered
 * report key, the active filters and the selected format (PDF/Excel/Word/CSV).
 * ========================================================= */
(function (window, document) {
    "use strict";

    const FORMATS = ["pdf", "xlsx", "docx", "csv"];
    const FALLBACK_URL = "/Reports/Download";

    let activeReport = null;
    let activeToken = null;
    let root = null;
    let toggle = null;
    let menu = null;
    let menuHead = null;
    let busy = false;

    function notify(type, message, title) {
        if (window.App && typeof window.App.toast === "function") {
            return window.App.toast(type, message, title);
        }

        if (type === "error") {
            console.error(message);
        } else {
            console.log(message);
        }

        return null;
    }

    function downloadBaseUrl() {
        return (root && root.getAttribute("data-report-download-url")) || FALLBACK_URL;
    }

    function register(config) {
        if (!config || !config.key) {
            console.warn("App.report.register: report key is required.");
            return function () { };
        }

        const token = {};
        activeToken = token;
        activeReport = {
            key: String(config.key),
            title: String(config.title || document.title || "Report"),
            filters: typeof config.filters === "function"
                ? config.filters
                : function () { return config.filters || {}; }
        };

        syncMenuState();

        return function unregister() {
            if (activeToken === token) {
                activeReport = null;
                activeToken = null;
                syncMenuState();
            }
        };
    }

    function activeFilters() {
        if (!activeReport) {
            return {};
        }

        try {
            const filters = activeReport.filters();
            return filters && typeof filters === "object" ? filters : {};
        } catch (error) {
            console.error("Report filters could not be read.", error);
            return {};
        }
    }

    function buildUrl(format) {
        const params = new URLSearchParams();
        params.set("report", activeReport.key);
        params.set("format", format);

        const filters = activeFilters();
        Object.keys(filters).forEach(function (key) {
            const value = filters[key];
            if (value === null || value === undefined) {
                return;
            }

            if (Array.isArray(value)) {
                value.forEach(function (item) {
                    if (item === null || item === undefined) {
                        return;
                    }

                    const text = String(item).trim();
                    if (text) {
                        params.append(key, text);
                    }
                });
                return;
            }

            const text = String(value).trim();
            if (text) {
                params.set(key, text);
            }
        });

        const base = downloadBaseUrl();
        return base + (base.indexOf("?") >= 0 ? "&" : "?") + params.toString();
    }

    function parseFileName(disposition) {
        if (!disposition) {
            return "";
        }

        let match = /filename\*\s*=\s*(?:UTF-8'')?([^;]+)/i.exec(disposition);
        if (match && match[1]) {
            try {
                return decodeURIComponent(match[1].trim().replace(/^"|"$/g, ""));
            } catch (error) {
                // Fall through to the plain filename parameter.
            }
        }

        match = /filename\s*=\s*"?([^";]+)"?/i.exec(disposition);
        return match && match[1] ? match[1].trim() : "";
    }

    function fallbackFileName(format) {
        const stem = (activeReport ? activeReport.title : "Report")
            .replace(/[^a-z0-9]+/gi, "-")
            .replace(/^-+|-+$/g, "") || "Report";
        const now = new Date();
        const pad = function (value) { return String(value).padStart(2, "0"); };
        const stamp = String(now.getFullYear()) + pad(now.getMonth() + 1) + pad(now.getDate())
            + "_" + pad(now.getHours()) + pad(now.getMinutes());
        const extension = format === "xlsx" ? "xlsx"
            : format === "docx" ? "docx"
                : format === "csv" ? "csv" : "pdf";
        return stem + "_" + stamp + "." + extension;
    }

    function saveBlob(blob, fileName) {
        const objectUrl = URL.createObjectURL(blob);
        const link = document.createElement("a");
        link.href = objectUrl;
        link.download = fileName;
        link.style.display = "none";
        document.body.appendChild(link);
        link.click();
        link.remove();
        window.setTimeout(function () {
            URL.revokeObjectURL(objectUrl);
        }, 1500);
    }

    async function readErrorMessage(response) {
        const contentType = (response.headers.get("content-type") || "").toLowerCase();
        if (contentType.indexOf("application/json") >= 0) {
            try {
                const body = await response.json();
                if (body && body.message) {
                    return body.message;
                }
            } catch (error) {
                // Use the friendly fallback below.
            }
        }

        return response.status === 403
            ? "You do not have permission to download this report."
            : "Could not generate the report. Please try again.";
    }

    async function download(format) {
        const normalized = String(format || "").toLowerCase();
        if (FORMATS.indexOf(normalized) < 0) {
            return;
        }

        if (busy) {
            return;
        }

        if (!activeReport) {
            notify("info", "Open a report page to download it as PDF, Excel, Word or CSV.", "Report");
            return;
        }

        setBusy(true);
        try {
            const response = await window.fetch(buildUrl(normalized), {
                method: "GET",
                credentials: "same-origin",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "Accept": "*/*"
                }
            });

            const contentType = (response.headers.get("content-type") || "").toLowerCase();
            if (!response.ok) {
                throw new Error(await readErrorMessage(response));
            }

            if (contentType.indexOf("text/html") >= 0) {
                throw new Error("Your session may have expired. Refresh the page and try again.");
            }

            const blob = await response.blob();
            const fileName = parseFileName(response.headers.get("content-disposition"))
                || fallbackFileName(normalized);
            saveBlob(blob, fileName);
            notify("success", fileName + " downloaded.", "Report ready");
        } catch (error) {
            notify(
                "error",
                error && error.message ? error.message : "Could not download the report.",
                "Report download failed");
        } finally {
            setBusy(false);
        }
    }

    function setBusy(value) {
        busy = value;
        if (!root) {
            return;
        }

        root.classList.toggle("is-busy", value);
        if (toggle) {
            toggle.disabled = value;
        }

        if (menu) {
            menu.querySelectorAll("[data-report-format]").forEach(function (item) {
                item.disabled = value;
            });
        }
    }

    function syncMenuState() {
        if (!root) {
            root = document.querySelector("[data-report-menu]");
            if (root) {
                bindMenu();
            }
        }

        if (!root) {
            return;
        }

        if (activeReport) {
            root.setAttribute("data-report-key", activeReport.key);
        } else {
            root.removeAttribute("data-report-key");
        }

        if (menuHead) {
            menuHead.textContent = activeReport
                ? "Download " + activeReport.title
                : "Download active report";
        }
    }

    function positionMenu() {
        if (!menu || !toggle) {
            return;
        }

        const isMobile = window.matchMedia && window.matchMedia("(max-width: 600px)").matches;
        menu.classList.toggle("is-mobile", isMobile);
        if (isMobile) {
            const rect = toggle.getBoundingClientRect();
            menu.style.top = Math.round(rect.bottom + 8) + "px";
            menu.style.right = "10px";
        } else {
            menu.style.top = "";
            menu.style.right = "";
        }
    }

    function setOpen(open) {
        if (!menu || !toggle) {
            return;
        }

        if (open) {
            positionMenu();
        }

        menu.hidden = !open;
        toggle.setAttribute("aria-expanded", open ? "true" : "false");
    }

    function focusFormatItem(offset, fromCurrent) {
        if (!menu) {
            return;
        }

        const items = Array.from(menu.querySelectorAll("[data-report-format]"));
        if (items.length === 0) {
            return;
        }

        let index = fromCurrent ? items.indexOf(document.activeElement) : -1;
        if (index < 0) {
            index = offset > 0 ? 0 : items.length - 1;
        } else {
            index = (index + offset + items.length) % items.length;
        }

        items[index].focus();
    }

    function bindMenu() {
        toggle = root.querySelector("[data-report-toggle]");
        menu = root.querySelector(".topbar-report-menu") || root.querySelector("[role='menu']");
        menuHead = root.querySelector(".topbar-report-menu-head");

        if (!toggle || !menu) {
            return;
        }

        toggle.addEventListener("click", function (event) {
            event.stopPropagation();
            setOpen(menu.hidden);
        });

        toggle.addEventListener("keydown", function (event) {
            if (event.key === "ArrowDown") {
                event.preventDefault();
                setOpen(true);
                focusFormatItem(1, false);
            } else if (event.key === "Escape") {
                setOpen(false);
            }
        });

        menu.querySelectorAll("[data-report-format]").forEach(function (item) {
            item.addEventListener("click", function () {
                const format = item.getAttribute("data-report-format");
                setOpen(false);
                download(format);
            });
        });

        root.addEventListener("keydown", function (event) {
            if (event.target === toggle) {
                return;
            }

            if (event.key === "Escape") {
                setOpen(false);
                toggle.focus();
            } else if (event.key === "ArrowDown") {
                event.preventDefault();
                focusFormatItem(1, true);
            } else if (event.key === "ArrowUp") {
                event.preventDefault();
                focusFormatItem(-1, true);
            } else if (event.key === "Home") {
                event.preventDefault();
                focusFormatItem(1, false);
            } else if (event.key === "End") {
                event.preventDefault();
                focusFormatItem(-1, false);
            } else if (event.key === "Tab") {
                setOpen(false);
            }
        });

        document.addEventListener("click", function (event) {
            if (!root.contains(event.target)) {
                setOpen(false);
            }
        });

        window.addEventListener("resize", function () {
            if (menu && !menu.hidden) {
                positionMenu();
            }
        });

        syncMenuState();
    }

    function init() {
        syncMenuState();
    }

    const api = {
        register: register,
        download: download,
        buildUrl: function (format) {
            return activeReport ? buildUrl(format) : "";
        },
        hasReport: function () {
            return Boolean(activeReport);
        },
        getActiveReport: function () {
            return activeReport ? { key: activeReport.key, title: activeReport.title } : null;
        }
    };

    window.ReportTool = api;
    if (window.App) {
        window.App.report = api;
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", init);
    } else {
        init();
    }
})(window, document);
