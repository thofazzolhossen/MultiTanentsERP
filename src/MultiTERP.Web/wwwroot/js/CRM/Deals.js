/* =========================================================
 * Deals
 * Converted leads presented as a deal board.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("Deals.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("DealsPage");
        const gridElement = document.getElementById("DealsGrid");

        if (!page || !gridElement) {
            return;
        }

        const config = page.dataset;
        const canViewLead = config.canViewLead === "true";
        const canRevert = config.canRevert === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();
        let focusLeadId = config.focusLeadId || "";
        const state = {
            rows: [],
            grid: null
        };

        const icons = window.AppIcons;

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

        function badge(value) {
            if (!value) {
                return '<span class="muted">-</span>';
            }

            return window.CommonGrid
                ? window.CommonGrid.colorBadge(value)
                : escapeHtml(value);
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

        function findDeal(id) {
            const wanted = String(id || "").toLowerCase();
            return state.rows.find(function (row) {
                return String(row.id || "").toLowerCase() === wanted;
            });
        }

        function removeDeal(data, trigger) {
            const $button = $(trigger);
            if ($button.prop("disabled")) {
                return;
            }

            $button.prop("disabled", true).addClass("is-busy");

            $.ajax({
                url: config.revertUrl,
                method: "POST",
                dataType: "json",
                data: { id: data.id, __RequestVerificationToken: antiForgeryToken },
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .done(function (response) {
                    toast("success", response.message || "Deal removed.");

                    state.rows = state.rows.filter(function (row) {
                        return row.id !== data.id;
                    });

                    window.location.href = response.leadUrl || makeUrl(config.leadUrl, data.id);
                })
                .fail(function (xhr) {
                    $button.prop("disabled", false).removeClass("is-busy");

                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to remove this deal.");
                    } else {
                        toast("error", "Unable to remove the deal.");
                    }
                });
        }

        function showAllDeals() {
            if (state.grid) {
                state.grid.setRowData(state.rows);
            }

            $("#dealsFocus").prop("hidden", true);
            focusLeadId = "";
            updateUrl(null);
        }

        function applyFocus() {
            if (!focusLeadId) {
                return;
            }

            const deal = findDeal(focusLeadId);
            if (!deal) {
                if (state.rows.length) {
                    toast("warning", "No deal was found for that lead. Showing all deals.");
                }
                updateUrl(null);
                focusLeadId = "";
                return;
            }

            if (state.grid) {
                state.grid.setRowData([deal]);
            }

            $("#dealsFocusName").text(deal.name || "Deal");
            $("#dealsFocus").prop("hidden", false);
        }

        const columns = [
            {
                field: "name",
                headerName: "Deal",
                flex: 1.7,
                minWidth: 190,
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }

                    return "<strong>" + escapeHtml(params.value) + "</strong>" +
                        '<div class="muted">' + escapeHtml(params.data.companyName) + "</div>";
                }
            },
            {
                headerName: "Contact",
                flex: 1.8,
                minWidth: 200,
                valueGetter: function (params) {
                    return params.data ? params.data.email : "";
                },
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }

                    return escapeHtml(params.data.email) +
                        '<div class="muted">' + escapeHtml(params.data.phone) + "</div>";
                }
            },
            {
                field: "leadStageName",
                headerName: "Stage",
                flex: 1,
                minWidth: 120,
                cellRenderer: function (params) {
                    return params.data ? badge(params.value) : "";
                }
            },
            {
                field: "leadSourceName",
                headerName: "Source",
                flex: 1,
                minWidth: 120,
                cellRenderer: function (params) {
                    return params.data ? badge(params.value) : "";
                }
            },
            {
                field: "estimatedBudget",
                headerName: "Deal value",
                flex: 1,
                minWidth: 130,
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }

                    return window.CommonGrid
                        ? window.CommonGrid.number(params.value)
                        : escapeHtml(params.value);
                }
            },
            {
                field: "expectedCloseDate",
                headerName: "Expected close",
                flex: 1.4,
                minWidth: 190,
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }

                    if (!params.value) {
                        return '<span class="muted">-</span>';
                    }

                    const dateText = window.CommonGrid
                        ? window.CommonGrid.date(params.value)
                        : escapeHtml(String(params.value).slice(0, 10));

                    const relative = window.CommonGrid
                        ? window.CommonGrid.relativeDayBadge(params.value, false)
                        : "";

                    return '<span class="cg-date-with-badge">' +
                        "<span>" + escapeHtml(dateText) + "</span>" +
                        relative +
                        "</span>";
                }
            },
            {
                field: "convertedToDealTime",
                headerName: "Converted on",
                flex: 1.3,
                minWidth: 180,
                cellRenderer: function (params) {
                    if (!params.data) {
                        return "";
                    }

                    if (!params.value) {
                        return '<span class="muted">-</span>';
                    }

                    return window.CommonGrid
                        ? escapeHtml(window.CommonGrid.dateTime(params.value))
                        : escapeHtml(params.value);
                }
            },
            {
                field: "assignedUserName",
                headerName: "Owner",
                flex: 1.2,
                minWidth: 150,
                valueFormatter: function (params) {
                    return params.value || "Unassigned";
                }
            },
            {
                headerName: "Actions",
                flex: 0.9,
                minWidth: 120,
                filter: false,
                sortable: false,
                resizable: false,
                cellRenderer: function (params) {
                    if (!params.data || (!canViewLead && !canRevert)) {
                        return '<span class="muted">-</span>';
                    }

                    const wrap = document.createElement("div");
                    wrap.className = "cg-row-actions";

                    if (canRevert) {
                        const backButton = document.createElement("button");
                        backButton.type = "button";
                        backButton.className = "icon-btn icon-btn-back";
                        backButton.title = "Remove " + params.data.name + " from deals and go back to leads";
                        backButton.setAttribute("aria-label", backButton.title);
                        backButton.innerHTML = icons.back;
                        backButton.addEventListener("click", function () {
                            removeDeal(params.data, backButton);
                        });
                        wrap.appendChild(backButton);
                    } else {
                        const link = document.createElement("a");
                        link.className = "icon-btn icon-btn-back";
                        link.href = makeUrl(config.leadUrl, params.data.id);
                        link.title = "Back to leads";
                        link.setAttribute("aria-label", "Back to leads");
                        link.innerHTML = icons.back;
                        wrap.appendChild(link);
                    }

                    return wrap;
                }
            }
        ];

        function buildGrid() {
            state.grid = window.initGrid("DealsGrid", {
                title: "Deals",
                exportFileName: "deals.csv",
                countLabel: "Showing {count} deals",
                rowData: state.rows,
                columnDefs: columns
            });

            applyFocus();
        }

        $("#dealsShowAll").on("click", showAllDeals);

        $.ajax({
            url: config.listUrl,
            method: "GET",
            dataType: "json",
            headers: { "X-Requested-With": "XMLHttpRequest" }
        })
            .done(function (rows) {
                state.rows = Array.isArray(rows) ? rows : [];
                buildGrid();
            })
            .fail(function (xhr) {
                if (xhr.status === 403 || xhr.status === 401) {
                    toast("error", "You do not have permission to view deals.");
                } else {
                    toast("error", "Unable to load deals.");
                }

                state.rows = [];
                buildGrid();
            });
    });
})(window.jQuery);
