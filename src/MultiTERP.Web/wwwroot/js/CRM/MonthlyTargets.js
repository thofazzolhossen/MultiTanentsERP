/* =========================================================
 * Monthly Targets
 * Per-owner revenue goals, tracked against won deals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("MonthlyTargets.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("MonthlyTargetsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();
        const icons = window.AppIcons;

        const moneyFormatter = new Intl.NumberFormat("en-US", {
            style: "currency",
            currency: "USD",
            maximumFractionDigits: 0
        });

        let grid = null;
        let pendingDelete = null;
        let lastFocusedElement = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function escapeHtml(value) {
            return String(value === null || value === undefined ? "" : value)
                .replace(/&/g, "&amp;")
                .replace(/</g, "&lt;")
                .replace(/>/g, "&gt;")
                .replace(/"/g, "&quot;")
                .replace(/'/g, "&#39;");
        }

        function money(value) {
            return moneyFormatter.format(Number(value) || 0);
        }

        function pct(value) {
            return (Number(value) || 0).toFixed(1) + "%";
        }

        function padMonth(value) {
            return String(value).padStart(2, "0");
        }

        function monthValue(year, month) {
            return String(year) + "-" + padMonth(month);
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

        function setText(id, value) {
            const element = document.getElementById(id);
            if (element) {
                element.textContent = value;
            }
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load monthly targets.");
                });
        }

        function paceText(summary) {
            if (Number(summary.targetAmount) <= 0) {
                return "No goal set";
            }

            if (Number(summary.remainingAmount) <= 0) {
                return "Goal reached";
            }

            return Number(summary.daysLeft) <= 0
                ? "Final day"
                : money(summary.dailyPaceNeeded) + " / day needed";
        }

        function daysLeftText(summary) {
            if (Number(summary.targetAmount) <= 0) {
                return "Set a goal to start tracking pace";
            }

            const days = Number(summary.daysLeft) || 0;
            if (days <= 0) {
                return "Final day of the month";
            }

            return days === 1 ? "1 day left" : days + " days left";
        }

        function ownerCountText(summary) {
            const count = Number(summary.targetCount) || 0;
            return count === 1 ? "1 owner target" : count + " owner targets";
        }

        function applySummary(summary) {
            setText("mtHeroTitle", (Number(summary.targetCount) || 0) === 0
                ? summary.monthLabel + " team target not set"
                : summary.monthLabel + " team revenue target");
            setText("mtHeroInsight", summary.insight);
            setText("mtTargetValue", money(summary.targetAmount));
            setText("mtTargetCaption", ownerCountText(summary));
            setText("mtAchievedValue", money(summary.achievedAmount));
            setText("mtWonDeals", String(summary.wonDeals));
            setText("mtRemainingValue", Number(summary.targetAmount) <= 0 ? "—" : money(summary.remainingAmount));
            setText("mtDailyPace", paceText(summary));
            setText("mtAttainmentValue", pct(summary.attainmentPercent));
            setText("mtStatus", summary.status);
            setText("mtDaysLeft", daysLeftText(summary));
            setText("mtExpectedPace", Number(summary.targetAmount) > 0
                ? "Expected pace " + pct(summary.expectedPacePercent)
                : "No pace yet");

            const status = document.getElementById("mtStatus");
            if (status) {
                status.className = "mt-status is-" + (summary.statusTone || "muted");
            }

            const donut = document.getElementById("mtDonut");
            if (donut) {
                const degrees = Math.min(100, Math.max(0, Number(summary.attainmentPercent) || 0)) * 3.6;
                donut.style.background = Number(summary.targetAmount) > 0
                    ? "conic-gradient(var(--primary) 0 " + degrees + "deg, #E3EDEA " + degrees + "deg 360deg)"
                    : "conic-gradient(#E3EDEA 0 360deg)";
            }
        }

        function refreshSummary() {
            return ajax({ url: config.summaryUrl, method: "GET" })
                .done(applySummary)
                .fail(function () {
                    toast("error", "Failed to refresh the target summary.");
                });
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]), select, textarea").first();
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

        function clearFormErrors() {
            $("#monthlyTargetFormError").prop("hidden", true).text("");
            $("#monthlyTargetForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#monthlyTargetFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const $target = $('#monthlyTargetForm [data-field-error="' + field + '"]');

                    if ($target.length) {
                        $target.text(text);
                        if (!firstInvalid) {
                            firstInvalid = $target.closest(".field").find("input, select, textarea").first();
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

        function resetForm() {
            const form = document.getElementById("monthlyTargetForm");
            form.reset();
            $("#monthlyTargetId").val("");
            clearFormErrors();
        }

        function defaultCreateMonth() {
            return monthValue(Number(config.defaultYear), Number(config.defaultMonth));
        }

        function openEditor(data) {
            resetForm();

            if (data && data.id) {
                $("#monthlyTargetId").val(data.id);
                $("#monthlyTargetOwner").val(data.assignedUserId || "");
                $("#monthlyTargetMonth").val(monthValue(data.year, data.month));
                $("#monthlyTargetAmount").val(data.targetAmount);
                $("#monthlyTargetNotes").val(data.notes || "");
                $("#monthlyTargetModalTitle").text("Edit monthly target");
                $("#monthlyTargetSaveText").text("Save changes");
            } else {
                $("#monthlyTargetOwner").val(config.defaultOwnerId || "");
                $("#monthlyTargetMonth").val(defaultCreateMonth());
                $("#monthlyTargetModalTitle").text("Set monthly target");
                $("#monthlyTargetSaveText").text("Save target");
            }

            openModal($("#monthlyTargetModal"));
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            const owner = data.ownerName ? data.ownerName + " · " : "";
            $("#deleteMonthlyTargetName").text(owner + (data.monthLabel || "this month"));
            openModal($("#deleteMonthlyTargetModal"));
        }

        $("#mtAddTarget").on("click", function () {
            openEditor(null);
        });

        $("#monthlyTargetForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const ownerId = $("#monthlyTargetOwner").val();
            const monthParts = String($("#monthlyTargetMonth").val() || "").split("-");
            const year = Number(monthParts[0]);
            const month = Number(monthParts[1]);

            if (!ownerId) {
                showFormErrors({
                    message: "Choose the owner for this target.",
                    errors: { AssignedUserId: ["Choose an owner."] }
                });
                return;
            }

            if (!year || !month) {
                showFormErrors({
                    message: "Choose a month for the target.",
                    errors: { Month: ["Choose a month."] }
                });
                return;
            }

            const id = $("#monthlyTargetId").val();
            const isEdit = Boolean(id);
            const payload = {
                AssignedUserId: ownerId,
                Year: year,
                Month: month,
                TargetAmount: $("#monthlyTargetAmount").val(),
                Notes: $("#monthlyTargetNotes").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#monthlyTargetSave").prop("disabled", true);
            const request = ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            });

            request
                .done(function (response) {
                    closeModal($("#monthlyTargetModal"));
                    toast("success", response.message || (isEdit ? "Monthly target updated." : "Monthly target saved."));
                    if (grid) {
                        grid.refresh();
                    }
                    refreshSummary();
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save monthly targets.");
                    } else {
                        toast("error", "Unable to save the monthly target.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteMonthlyTarget").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    closeModal($("#deleteMonthlyTargetModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Monthly target deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                    refreshSummary();
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete monthly targets.");
                    } else {
                        toast("error", "Unable to delete the monthly target.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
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

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>Set monthly target</span>",
                className: "cg-btn cg-btn-primary",
                title: "Set a revenue target for an owner",
                onClick: function () {
                    openEditor(null);
                }
            });
        }

        grid = window.initGrid("MonthlyTargetsGrid", {
            title: "Monthly targets",
            exportFileName: "monthly-targets.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "monthLabel",
                    headerName: "Month",
                    flex: 1.2,
                    minWidth: 220,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const tag = params.data.isCurrentMonth
                            ? '<span class="mt-current-tag">This month</span>'
                            : "";

                        return '<span class="mt-month-cell" title="' +
                            escapeHtml(params.value + (params.data.isCurrentMonth ? " · This month" : "")) + '">' +
                            '<strong class="mt-month-label">' + escapeHtml(params.value) + "</strong>" +
                            tag +
                            "</span>";
                    }
                },
                {
                    field: "ownerName",
                    headerName: "Assigned to",
                    flex: 1,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        return params.data
                            ? '<span class="mt-owner" title="' + escapeHtml(params.value) + '">' +
                              escapeHtml(params.value) + "</span>"
                            : "";
                    }
                },
                {
                    field: "targetAmount",
                    headerName: "Target",
                    flex: 1,
                    minWidth: 110,
                    type: "numericColumn",
                    cellClass: "mt-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? money(params.value) : "";
                    }
                },
                {
                    field: "achievedAmount",
                    headerName: "Achieved",
                    flex: 1,
                    minWidth: 110,
                    type: "numericColumn",
                    cellClass: "mt-num-cell",
                    cellRenderer: function (params) {
                        return params.data ? money(params.value) : "";
                    }
                },
                {
                    field: "attainmentPercent",
                    headerName: "Attainment",
                    flex: 1.5,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const value = Number(params.value) || 0;
                        const width = Math.min(100, Math.max(0, value));

                        return '<div class="mt-progress" title="' + escapeHtml(pct(value)) + '">' +
                            '<span class="mt-progress-track"><span class="mt-progress-bar" style="width: ' + width + '%"></span></span>' +
                            '<span class="mt-progress-label">' + escapeHtml(pct(value)) + "</span>" +
                            "</div>";
                    }
                },
                {
                    field: "remainingAmount",
                    headerName: "Remaining",
                    flex: 1,
                    minWidth: 120,
                    type: "numericColumn",
                    cellClass: "mt-num-cell",
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return Number(params.value) <= 0
                            ? '<span class="mt-met">Met</span>'
                            : money(params.value);
                    }
                },
                {
                    field: "wonDeals",
                    headerName: "Deals",
                    flex: 0.5,
                    minWidth: 75,
                    type: "numericColumn",
                    cellClass: "mt-num-cell"
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 0.9,
                    minWidth: 130,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return '<span class="mt-status is-' + escapeHtml(params.data.statusTone || "muted") + '">' +
                            escapeHtml(params.value) + "</span>";
                    }
                },
                {
                    field: "notes",
                    headerName: "Notes",
                    flex: 1.4,
                    minWidth: 180,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 115,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit " + params.data.monthLabel + " target";
                            editButton.setAttribute("aria-label", "Edit " + params.data.monthLabel + " target");
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditor(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete " + params.data.monthLabel + " target";
                            deleteButton.setAttribute("aria-label", "Delete " + params.data.monthLabel + " target");
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
