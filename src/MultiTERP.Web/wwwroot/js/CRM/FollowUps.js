/* =========================================================
 * Follow-ups
 * Smart, priority-ranked queue with quick rescheduling.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("FollowUps.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("FollowUpsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canUpdate = config.canUpdate === "true";
        const canViewDetails = config.canViewDetails === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();

        const icons = {
            view: '<i class="fa-solid fa-eye" aria-hidden="true"></i>',
            schedule: '<i class="fa-solid fa-calendar-day" aria-hidden="true"></i>',
            refresh: '<i class="fa-solid fa-rotate" aria-hidden="true"></i>'
        };

        const state = {
            bucket: "all",
            rows: [],
            summary: null,
            grid: null
        };

        let pendingLead = null;
        let lastFocusedElement = null;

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

        function ajax(options) {
            return $.ajax($.extend({
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }, options));
        }

        function number(value) {
            return window.CommonGrid
                ? window.CommonGrid.number(value)
                : (value == null ? "-" : String(value));
        }

        function date(value) {
            return window.CommonGrid
                ? window.CommonGrid.date(value)
                : (value ? String(value).slice(0, 10) : "-");
        }

        function pad(value) {
            return String(value).padStart(2, "0");
        }

        function localTodayIso() {
            const now = new Date();
            return now.getFullYear() + "-" + pad(now.getMonth() + 1) + "-" + pad(now.getDate());
        }

        function isoDate(value) {
            return value ? String(value).slice(0, 10) : "";
        }

        function bucketMatches(row, bucket) {
            if (bucket === "all") {
                return true;
            }

            if (bucket === "week") {
                return row.bucket === "upcoming"
                    && row.daysUntilFollowUp !== null
                    && row.daysUntilFollowUp !== undefined
                    && row.daysUntilFollowUp <= 7;
            }

            return row.bucket === bucket;
        }

        function filterRows(rows) {
            return (rows || []).filter(function (row) {
                return bucketMatches(row, state.bucket);
            });
        }

        function bucketTotal(bucket) {
            const summary = state.summary;

            if (!summary) {
                return 0;
            }

            return {
                all: summary.totalActive,
                overdue: summary.overdueCount,
                today: summary.dueTodayCount,
                week: summary.upcomingCount,
                unscheduled: summary.unscheduledCount
            }[bucket] || 0;
        }

        function updateFilterHint() {
            const count = filterRows(state.rows).length;
            const total = bucketTotal(state.bucket);
            const label = {
                all: "active lead(s) ranked by urgency, value and lead age.",
                overdue: "overdue lead(s) — the top of this list is today's priority.",
                today: "lead(s) due for follow-up today.",
                week: "lead(s) coming up in the next 7 days.",
                unscheduled: "active lead(s) with no follow-up date yet."
            }[state.bucket] || "lead(s) in this view.";

            const prefix = count < total
                ? "Showing the top " + count + " of " + total
                : String(count);

            $("#fuFilterHint").text(prefix + " " + label);
        }

        function syncBucketUi() {
            $("[data-bucket]").each(function () {
                $(this).toggleClass("is-active", $(this).data("bucket") === state.bucket)
                    .attr("aria-pressed", $(this).data("bucket") === state.bucket ? "true" : "false");
            });
        }

        function setBucket(bucket) {
            state.bucket = bucket;
            syncBucketUi();
            updateFilterHint();

            if (state.grid) {
                state.grid.setRowData(filterRows(state.rows));
            }
        }

        function dayLabel(days) {
            if (days === null || days === undefined) {
                return "—";
            }

            const abs = Math.abs(days);
            return abs + (abs === 1 ? " day" : " days");
        }

        function renderSummary(summary) {
            summary = summary || {};

            $("#fuTotal").text(summary.totalActive || 0);
            $("#fuOverdue").text(summary.overdueCount || 0);
            $("#fuDueToday").text(summary.dueTodayCount || 0);
            $("#fuUpcoming").text(summary.upcomingCount || 0);
            $("#fuUnscheduled").text(summary.unscheduledCount || 0);

            $("#fuPipelineValue").text(number(summary.pipelineValue || 0));
            $("#fuOverdueValue").text(number(summary.overdueValue || 0));
            $("#fuOldestOverdue").text(
                summary.oldestOverdueDays
                    ? dayLabel(summary.oldestOverdueDays)
                    : "—"
            );

            let insight;

            if ((summary.overdueCount || 0) > 0) {
                insight = summary.overdueCount + " lead(s) are overdue, worth " +
                    number(summary.overdueValue || 0) +
                    ". The oldest is " + dayLabel(summary.oldestOverdueDays) +
                    " late — start at the top of the queue.";
            } else if ((summary.dueTodayCount || 0) > 0) {
                insight = summary.dueTodayCount + " follow-up(s) are due today. Clear them before new work lands.";
            } else if ((summary.upcomingCount || 0) > 0) {
                insight = "Nothing is overdue. You have " + summary.upcomingCount +
                    " follow-up(s) in the next 7 days.";
            } else if ((summary.unscheduledCount || 0) > 0) {
                insight = summary.unscheduledCount +
                    " active lead(s) have no follow-up scheduled. Schedule the next touch to keep them moving.";
            } else {
                insight = "Your active pipeline is clear. New follow-ups will appear here automatically.";
            }

            $("#fuInsight").text(insight);
            updateFilterHint();
        }

        function loadBoard() {
            return ajax({ url: config.boardUrl, method: "GET" })
                .then(function (board) {
                    state.rows = board && Array.isArray(board.rows) ? board.rows : [];
                    state.summary = board ? board.summary : null;
                    renderSummary(state.summary);
                    return filterRows(state.rows);
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view follow-ups.");
                    } else {
                        toast("error", "Unable to load follow-ups.");
                    }
                });
        }

        function priorityCell(row) {
            const label = String(row.priorityLabel || "Low");
            return '<span class="fu-priority fu-priority-' + label.toLowerCase() + '">' +
                escapeHtml(label) +
                '</span><div class="fu-score">Score ' + (row.priorityScore || 0) + "</div>";
        }

        function followUpCell(row) {
            if (!row.nextFollowUpDate) {
                return '<span class="fu-unscheduled">Not scheduled</span>';
            }

            return '<span class="cg-date-with-badge">' +
                "<span>" + escapeHtml(date(row.nextFollowUpDate)) + "</span>" +
                CommonGrid.relativeDayBadge(row.nextFollowUpDate, false) +
                "</span>" +
                '<div class="fu-action-hint">' + escapeHtml(row.suggestedAction || "") + "</div>";
        }

        function statusCell(row) {
            const map = {
                overdue: "badge-danger",
                today: "badge-warning badge-blink",
                upcoming: "badge-info",
                unscheduled: "badge-muted"
            };
            const className = map[row.bucket] || "badge-muted";
            return '<span class="badge ' + className + '">' + escapeHtml(row.status) + "</span>";
        }

        function actionsCell(row) {
            const wrap = document.createElement("div");
            wrap.className = "cg-row-actions";

            if (canViewDetails) {
                const view = document.createElement("a");
                view.className = "icon-btn icon-btn-view";
                view.href = makeUrl(config.detailsUrl, row.id);
                view.title = "View " + row.name;
                view.setAttribute("aria-label", view.title);
                view.innerHTML = icons.view;
                wrap.appendChild(view);
            }

            if (canUpdate) {
                const schedule = document.createElement("button");
                schedule.type = "button";
                schedule.className = "icon-btn icon-btn-schedule";
                schedule.title = "Reschedule follow-up for " + row.name;
                schedule.setAttribute("aria-label", schedule.title);
                schedule.innerHTML = icons.schedule;
                schedule.addEventListener("click", function () {
                    openScheduleModal(row);
                });
                wrap.appendChild(schedule);
            }

            if (!wrap.children.length) {
                return '<span class="muted">-</span>';
            }

            return wrap;
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]), textarea, select").first();
                ($field.length ? $field : $modal.find("button").first()).trigger("focus");
            }, 30);
        }

        function closeModal($modal) {
            $modal.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }

            if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
                lastFocusedElement.focus();
                lastFocusedElement = null;
            }
        }

        function renderModalLead(row) {
            $("#followUpLeadPreview").html(
                '<span class="fu-modal-avatar" aria-hidden="true">' + escapeHtml(initials(row.name)) + "</span>" +
                '<span class="fu-modal-copy">' +
                    "<strong>" + escapeHtml(row.name) + "</strong>" +
                    '<span class="muted">' + escapeHtml(row.companyName || "No company") + "</span>" +
                    '<span class="fu-modal-meta">' +
                        '<span class="badge ' + (row.leadStageName ? "badge-tenant" : "badge-muted") + '">' +
                            escapeHtml(row.leadStageName || "No stage") +
                        "</span>" +
                        "<span>Budget " + escapeHtml(number(row.estimatedBudget)) + "</span>" +
                    "</span>" +
                "</span>"
            );
        }

        function initials(name) {
            const parts = String(name || "").trim().split(/\s+/).filter(Boolean).slice(0, 2);
            return parts.length
                ? parts.map(function (part) { return part.charAt(0).toUpperCase(); }).join("")
                : "--";
        }

        function openScheduleModal(row) {
            pendingLead = row;
            $("#followUpLeadId").val(row.id);
            renderModalLead(row);
            $("#followUpDate").val(row.nextFollowUpDate ? isoDate(row.nextFollowUpDate) : localTodayIso());
            $("#followUpNote").val("");
            $("#followUpFormError").prop("hidden", true).text("");
            $("#followUpForm [data-field-error]").text("");
            openModal($("#followUpModal"));
        }

        function setQuickDate(days) {
            const target = new Date();
            target.setDate(target.getDate() + days);
            $("#followUpDate").val(
                target.getFullYear() + "-" + pad(target.getMonth() + 1) + "-" + pad(target.getDate())
            );
        }

        $("[data-bucket]").on("click", function () {
            setBucket($(this).data("bucket") || "all");
        });

        $("[data-quick-days]").on("click", function () {
            setQuickDate(parseInt($(this).data("quick-days"), 10) || 1);
        });

        $("[data-modal-close]").on("click", function () {
            closeModal($(this).closest(".modal"));
        });

        $(".modal").on("mousedown", function (event) {
            if (event.target === this) {
                closeModal($(this));
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape") {
                const $open = $(".modal.is-open").last();
                if ($open.length) {
                    closeModal($open);
                }
            }
        });

        $("#followUpForm").on("submit", function (event) {
            event.preventDefault();

            if (!pendingLead) {
                return;
            }

            const dateValue = $("#followUpDate").val();
            $("#followUpFormError").prop("hidden", true).text("");
            $("#followUpForm [data-field-error]").text("");

            if (!dateValue) {
                $("#followUpForm [data-field-error='NextFollowUpDate']").text("Choose a follow-up date.");
                $("#followUpDate").trigger("focus");
                return;
            }

            const $save = $("#followUpSave").prop("disabled", true);

            ajax({
                url: makeUrl(config.rescheduleUrl, pendingLead.id),
                method: "POST",
                data: {
                    NextFollowUpDate: dateValue,
                    Note: $("#followUpNote").val(),
                    __RequestVerificationToken: antiForgeryToken
                }
            })
                .done(function (response) {
                    closeModal($("#followUpModal"));
                    pendingLead = null;
                    toast("success", response.message || "Follow-up scheduled.");
                    if (state.grid) {
                        state.grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to reschedule follow-ups.");
                    } else if (xhr.status === 404) {
                        toast("error", "This lead no longer exists.");
                    } else {
                        $("#followUpFormError")
                            .text("Unable to save the follow-up. Please try again.")
                            .prop("hidden", false);
                    }
                })
                .always(function () {
                    $save.prop("disabled", false);
                });
        });

        const buttons = [
            {
                html: icons.refresh + "<span>Refresh</span>",
                className: "cg-btn",
                title: "Reload the follow-up queue",
                onClick: function () {
                    if (state.grid) {
                        state.grid.refresh();
                    }
                }
            }
        ];

        state.grid = window.initGrid("FollowUpsGrid", {
            title: "Priority queue",
            exportFileName: "follow-ups.csv",
            rowData: loadBoard,
            showSearch: true,
            searchPlaceholder: "Search leads, owners or stages...",
            buttons: buttons,
            gridOptions: {
                rowClassRules: {
                    "fu-row-overdue": function (params) {
                        return Boolean(params.data) && params.data.bucket === "overdue";
                    }
                }
            },
            columnDefs: [
                {
                    headerName: "Priority",
                    width: 118,
                    minWidth: 108,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? priorityCell(params.data) : "";
                    }
                },
                {
                    field: "name",
                    headerName: "Lead",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return "<strong>" + escapeHtml(params.data.name) + "</strong>" +
                            '<div class="muted">' + escapeHtml(params.data.companyName) + "</div>";
                    }
                },
                {
                    field: "nextFollowUpDate",
                    headerName: "Follow-up",
                    flex: 1.6,
                    minWidth: 210,
                    cellRenderer: function (params) {
                        return params.data ? followUpCell(params.data) : "";
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 130,
                    cellRenderer: function (params) {
                        return params.data ? statusCell(params.data) : "";
                    }
                },
                {
                    field: "leadStageName",
                    headerName: "Stage",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.colorBadge(params.value) : "";
                    }
                },
                {
                    field: "estimatedBudget",
                    headerName: "Budget",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data ? number(params.value) : "";
                    }
                },
                {
                    field: "assignedUserName",
                    headerName: "Owner",
                    flex: 1.1,
                    minWidth: 140,
                    valueFormatter: function (params) {
                        return params.value || "Unassigned";
                    }
                },
                {
                    field: "expectedCloseDate",
                    headerName: "Expected close",
                    flex: 1,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        if (!params.data || !params.value) {
                            return '<span class="muted">-</span>';
                        }

                        return escapeHtml(date(params.value));
                    }
                },
                {
                    headerName: "Actions",
                    width: 120,
                    minWidth: 110,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    pinned: "right",
                    cellRenderer: function (params) {
                        return params.data ? actionsCell(params.data) : "";
                    }
                }
            ]
        });

        syncBucketUi();
    });
})(window.jQuery);
