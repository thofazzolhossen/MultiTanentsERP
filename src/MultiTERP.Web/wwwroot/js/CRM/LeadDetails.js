/* =========================================================
 * Lead Details
 * Lead picker, smart profile cards and stage transition history.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeadDetails.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("LeadDetailsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const $select = $("#leadDetailsSelect");
        const $apply = $("#leadDetailsApply");
        const $empty = $("#leadDetailsEmpty");
        const $loading = $("#leadDetailsLoading");
        const $content = $("#leadDetailsContent");

        const state = {
            selectedId: null,
            detailRequest: null
        };

        const icons = {
            created: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13Zm3.03 4.28a.75.75 0 0 1 0 1.06l-3.5 3.5a.75.75 0 0 1-1.06 0l-1.5-1.5a.75.75 0 1 1 1.06-1.06L7 8.69l2.97-2.97a.75.75 0 0 1 1.06 0Z"/></svg>',
            transition: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M2.75 6.25a.75.75 0 0 1 .75-.75h6.44L8.22 3.78a.75.75 0 1 1 1.06-1.06l3.25 3.25a.75.75 0 0 1 0 1.06l-3.25 3.25a.75.75 0 0 1-1.06-1.06l1.72-1.72H3.5a.75.75 0 0 1-.75-.75Z"/><path d="M13.25 9.75a.75.75 0 0 1 .75.75v2.25a.75.75 0 0 1-.75.75H4a.75.75 0 0 1 0-1.5h8.5V10.5a.75.75 0 0 1 .75-.75Z"/></svg>',
            empty: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 1.5a6.5 6.5 0 1 0 0 13 6.5 6.5 0 0 0 0-13ZM8 4.75a.75.75 0 0 1 .75.75v2.69l1.72 1.72a.75.75 0 1 1-1.06 1.06l-2-2a.75.75 0 0 1-.22-.53V5.5A.75.75 0 0 1 8 4.75Z"/></svg>'
        };

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function escapeHtml(value) {
            return window.CommonGrid
                ? window.CommonGrid.escapeHtml(value)
                : $("<div>").text(value == null ? "" : value).html();
        }

        function makeUrl(template, id) {
            return String(template || "").replace("__id__", encodeURIComponent(id));
        }

        function badgeClass(text) {
            if (window.CommonGrid && typeof window.CommonGrid.colorBadgeClass === "function") {
                return window.CommonGrid.colorBadgeClass(text);
            }

            return "badge-tenant";
        }

        function stageBadge(name) {
            if (!name) {
                return '<span class="badge badge-muted">-</span>';
            }

            return '<span class="badge ' + badgeClass(name) + '">' + escapeHtml(name) + "</span>";
        }

        function formatNumber(value) {
            if (window.CommonGrid) {
                return window.CommonGrid.number(value);
            }

            return value == null ? "-" : String(value);
        }

        function formatDate(value) {
            if (window.CommonGrid) {
                return window.CommonGrid.date(value);
            }

            return value ? String(value).slice(0, 10) : "-";
        }

        function formatDateTime(value) {
            if (window.CommonGrid) {
                return window.CommonGrid.dateTime(value);
            }

            return value ? String(value) : "-";
        }

        function initials(name) {
            const parts = String(name || "").trim().split(/\s+/).filter(Boolean).slice(0, 2);
            if (parts.length === 0) {
                return "--";
            }

            return parts.map(function (part) {
                return part.charAt(0).toUpperCase();
            }).join("");
        }

        function dayDiff(value) {
            return window.CommonGrid && value
                ? window.CommonGrid.dayDiffFromToday(value)
                : null;
        }

        function relativeHint(value, converted) {
            if (converted) {
                return "Lead is converted";
            }

            const diff = dayDiff(value);
            if (diff === null || diff === undefined) {
                return null;
            }

            if (diff === 0) {
                return "Due today";
            }

            if (diff > 0) {
                return "In " + diff + (diff === 1 ? " day" : " days");
            }

            return "Overdue by " + Math.abs(diff) + (diff === -1 ? " day" : " days");
        }

        function setText(selector, value) {
            $(selector).text(value == null || value === "" ? "-" : value);
        }

        function setEmptyState(message) {
            $content.prop("hidden", true);
            $loading.prop("hidden", true);
            $empty.prop("hidden", false);

            if (message) {
                $empty.find("h2").text("Unable to load this lead");
                $empty.find("p").text(message);
            } else {
                $empty.find("h2").text("No lead selected");
                $empty.find("p").text("Select a lead above to see contact details, commercial insight and the stage transition timeline.");
            }
        }

        function setLoading() {
            $empty.prop("hidden", true);
            $content.prop("hidden", true);
            $loading.prop("hidden", false);
        }

        function defRow(label, value, isHtml) {
            return '<div class="ld-def">' +
                "<dt>" + escapeHtml(label) + "</dt>" +
                "<dd>" + (isHtml ? value : escapeHtml(value == null || value === "" ? "-" : value)) + "</dd>" +
                "</div>";
        }

        function renderOverview(lead) {
            $("#ldContactList").html(
                defRow("Email address", lead.email) +
                defRow("Phone number", lead.phone) +
                defRow("Assigned owner", lead.assignedUserName || "Unassigned") +
                defRow("Customer type", lead.customerTypeName)
            );

            $("#ldPipelineList").html(
                defRow("Current stage", stageBadge(lead.leadStageName), true) +
                defRow("Lead source", stageBadge(lead.leadSourceName), true) +
                defRow("Service", lead.serviceName) +
                defRow("External ID", lead.externalId)
            );

            $("#ldRemarks").text(lead.remarks || "No remarks were captured.");
        }

        function renderStats(lead) {
            const age = lead.creationTime
                ? Math.max(0, Math.floor((Date.now() - new Date(lead.creationTime).getTime()) / 86400000))
                : null;

            setText("#ldBudget", formatNumber(lead.estimatedBudget));
            setText("#ldExpectedClose", formatDate(lead.expectedCloseDate));
            setText("#ldNextFollowUp", formatDate(lead.nextFollowUpDate));
            setText("#ldAge", age === null ? "-" : age);

            const closeHint = relativeHint(lead.expectedCloseDate, false);
            $("#ldExpectedCloseHint").text(closeHint || "No close date set");

            const followUpHint = relativeHint(lead.nextFollowUpDate, lead.isConvertedToDeal);
            $("#ldNextFollowUpHint").text(followUpHint || "No follow-up scheduled");
        }

        function renderTimeline(history) {
            const $timeline = $("#ldTimeline");

            if (!history.length) {
                $timeline.html(
                    '<li class="ld-timeline-empty">' +
                    icons.empty +
                    "<div><strong>No stage history yet</strong>" +
                    '<p class="muted">Stage changes will appear here as the lead moves through the pipeline.</p></div>' +
                    "</li>"
                );
                return;
            }

            const items = history.map(function (item) {
                const previous = item.oldStageName;
                const flow = previous
                    ? stageBadge(previous) +
                      '<span class="ld-stage-arrow" aria-hidden="true">&rarr;</span>' +
                      stageBadge(item.newStageName)
                    : '<span class="badge badge-muted">Created</span>' +
                      '<span class="ld-stage-arrow" aria-hidden="true">&rarr;</span>' +
                      stageBadge(item.newStageName);

                return '<li class="ld-timeline-item">' +
                    '<span class="ld-timeline-dot ' + badgeClass(item.newStageName) + '" aria-hidden="true"></span>' +
                    '<div class="ld-timeline-card">' +
                        '<div class="ld-timeline-head">' +
                            '<div class="ld-stage-flow">' + flow + "</div>" +
                            '<span class="ld-timeline-date">' + escapeHtml(formatDateTime(item.creationTime)) + "</span>" +
                        "</div>" +
                        '<p class="ld-timeline-remark">' + escapeHtml(item.remarks || "No remarks recorded.") + "</p>" +
                        '<span class="ld-timeline-actor">' +
                            "<strong>" + escapeHtml(item.creatorName || "System") + "</strong>" +
                            (previous ? " moved the lead to " : " added the lead to ") +
                            escapeHtml(item.newStageName) +
                        "</span>" +
                    "</div>" +
                    "</li>";
            });

            $timeline.html(items.join(""));
        }

        function renderAudit(history) {
            const $audit = $("#ldAudit");

            if (!history.length) {
                $audit.html(
                    '<li class="ld-audit-empty">' +
                    icons.empty +
                    "<span>No audit entries recorded yet.</span>" +
                    "</li>"
                );
                return;
            }

            const items = history.slice().reverse().map(function (item) {
                const isCreated = !item.oldStageName;
                const title = isCreated ? "Lead added to pipeline" : "Stage changed";
                const detail = isCreated
                    ? "Entered at " + item.newStageName
                    : item.oldStageName + " moved to " + item.newStageName;

                return '<li class="ld-audit-item">' +
                    '<span class="ld-audit-icon ' + (isCreated ? "is-created" : "is-transition") + '" aria-hidden="true">' +
                        (isCreated ? icons.created : icons.transition) +
                    "</span>" +
                    '<div class="ld-audit-body">' +
                        "<strong>" + escapeHtml(title) + "</strong>" +
                        "<p>" + escapeHtml(detail) + "</p>" +
                        '<small>' + escapeHtml(formatDateTime(item.creationTime)) +
                            " &middot; " + escapeHtml(item.creatorName || "System") +
                        "</small>" +
                    "</div>" +
                    "</li>";
            });

            $audit.html(items.join(""));
        }

        function renderDetail(lead, history) {
            setText("#ldAvatar", initials(lead.name));
            setText("#ldName", lead.name);
            setText("#ldCompany", lead.companyName);
            setText("#ldEmail", lead.email);
            setText("#ldPhone", lead.phone);
            setText("#ldOwner", lead.assignedUserName || "Unassigned");
            setText("#ldSource", lead.leadSourceName);
            setText("#ldCreated", formatDate(lead.creationTime));

            $("#ldStageBadge").html(stageBadge(lead.leadStageName));
            $("#ldStatusBadge").html(
                window.CommonGrid
                    ? window.CommonGrid.followUpStatusBadge(lead.nextFollowUpDate, lead.isConvertedToDeal)
                    : ""
            );

            renderStats(lead);
            renderOverview(lead);
            renderTimeline(history);
            renderAudit(history);

            const count = history.length;
            $("#ldHistoryCount").text(count);
            $("#ldTransitionCount").text(count + (count === 1 ? " event" : " events"));

            $loading.prop("hidden", true);
            $empty.prop("hidden", true);
            $content.prop("hidden", false);
        }

        function updateUrl(id) {
            if (!window.history || !window.URL) {
                return;
            }

            const url = new URL(window.location.href);
            if (id) {
                url.searchParams.set("leadId", id);
            } else {
                url.searchParams.delete("leadId");
            }

            window.history.replaceState(null, "", url.toString());
        }

        function loadDetail(id) {
            state.selectedId = id;

            if (state.detailRequest && typeof state.detailRequest.abort === "function") {
                state.detailRequest.abort();
            }

            if (!id) {
                setEmptyState();
                updateUrl(null);
                return;
            }

            setLoading();

            const request = $.ajax({
                url: makeUrl(config.detailUrl, id),
                method: "GET",
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            });

            state.detailRequest = request;

            request
                .done(function (response) {
                    if (state.selectedId !== id) {
                        return;
                    }

                    updateUrl(id);
                    renderDetail(response.lead, response.history || []);
                })
                .fail(function (xhr, status) {
                    if (status === "abort") {
                        return;
                    }

                    if (xhr.status === 404) {
                        setEmptyState("This lead no longer exists or is not available.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        setEmptyState("You do not have permission to view this lead.");
                    } else {
                        setEmptyState("Something went wrong while loading the lead. Please try again.");
                    }

                    toast("error", "Unable to load lead details.");
                })
                .always(function () {
                    if (state.detailRequest === request) {
                        state.detailRequest = null;
                    }
                });
        }

        function fillLeadOptions(leads) {
            const current = state.selectedId;

            $select.empty();
            $select.append($("<option>").val("").text("Select a lead…"));

            leads
                .slice()
                .sort(function (a, b) {
                    return String(a.name || "").localeCompare(String(b.name || ""));
                })
                .forEach(function (lead) {
                    const label = String(lead.name || "Lead") +
                        (lead.companyName ? " — " + lead.companyName : "") +
                        (lead.leadStageName ? " (" + lead.leadStageName + ")" : "");
                    $select.append($("<option>").val(lead.id).text(label));
                });

            if (current && leads.some(function (lead) { return lead.id === current; })) {
                $select.val(current);
            }

            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($select);
            }
        }

        function loadLeads(preselectId) {
            $select.empty().append($("<option>").val("").text("Loading leads…"));

            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($select);
            }

            $.ajax({
                url: config.listUrl,
                method: "GET",
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .done(function (leads) {
                    fillLeadOptions(leads || []);

                    const wanted = preselectId ||
                        (window.URL ? new URLSearchParams(window.location.search).get("leadId") : null);

                    if (wanted) {
                        $select.val(wanted);
                        if (typeof window.refreshSelect2 === "function") {
                            window.refreshSelect2($select);
                        }
                        loadDetail(wanted, true);
                    } else {
                        setEmptyState();
                    }
                })
                .fail(function () {
                    $select.empty().append($("<option>").val("").text("Unable to load leads"));

                    if (typeof window.refreshSelect2 === "function") {
                        window.refreshSelect2($select);
                    }

                    setEmptyState("The lead list could not be loaded. Please refresh the page.");
                    toast("error", "Failed to load leads.");
                });
        }

        $select.on("change", function () {
            const id = $(this).val();

            if (id && state.selectedId === id && !$content.prop("hidden")) {
                return;
            }

            loadDetail(id || null);
        });

        $apply.on("click", function () {
            const id = $select.val();

            if (!id) {
                toast("warning", "Choose a lead first.");
                return;
            }

            loadDetail(id);
        });

        $(".ld-tab").on("click", function () {
            activateTab($(this).data("tab"));
        });

        $(".ld-tab").on("keydown", function (event) {
            if (event.key !== "ArrowRight" && event.key !== "ArrowLeft") {
                return;
            }

            event.preventDefault();
            const tabs = $(".ld-tab");
            const index = tabs.index(this);
            const next = event.key === "ArrowRight"
                ? tabs[(index + 1) % tabs.length]
                : tabs[(index - 1 + tabs.length) % tabs.length];

            $(next).trigger("focus").trigger("click");
        });

        function activateTab(name) {
            $(".ld-tab").each(function () {
                const active = $(this).data("tab") === name;
                $(this).toggleClass("is-active", active);
                $(this).attr("aria-selected", active ? "true" : "false");
            });

            $("#ldPanelOverview").toggleClass("is-active", name === "overview").prop("hidden", name !== "overview");
            $("#ldPanelHistory").toggleClass("is-active", name === "history").prop("hidden", name !== "history");
        }

        loadLeads();
    });
})(window.jQuery);
