/* =========================================================
 * HRM Overtime Adjustment
 * Adjust overtime entries with an auditable reason.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeAdjustment.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeAdjustmentGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;

        let grid = null;
        let pendingDelete = null;
        let lookups = null;
        let lookupsPromise = null;
        let entryOptions = [];
        let entryMap = {};

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load attendance options.");
                            resolve(null);
                        });
                });
            }

            return lookupsPromise;
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            const items = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#overtimeAdjustmentEmployee"), items, "All employees");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function formatDuration(value) {
            const total = Number(value) || 0;
            if (total <= 0) {
                return "0m";
            }
            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
        }

        function signedDuration(value) {
            const total = Number(value) || 0;
            if (total === 0) {
                return "0m";
            }
            return (total > 0 ? "+" : "-") + formatDuration(Math.abs(total));
        }

        function formatDateTime(value) {
            if (!value) {
                return "-";
            }
            return App.formatDate(value) + " " + App.formatTime(value);
        }

        function filterParams() {
            const params = {};
            const employeeId = $("#overtimeAdjustmentEmployee").val();
            const fromDate = $("#overtimeAdjustmentFromDate").val();
            const toDate = $("#overtimeAdjustmentToDate").val();
            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load overtime adjustments.");
                });
        }

        function loadEntries() {
            return new Promise(function (resolve) {
                ajax({ url: config.entriesUrl, method: "GET", data: filterParams() })
                    .done(function (data) {
                        entryOptions = data || [];
                        entryMap = {};
                        const items = entryOptions.map(function (entry) {
                            entryMap[entry.id] = entry;
                            return {
                                id: entry.id,
                                name: entry.employeeNo + " - " + entry.employeeName + " - " +
                                    App.formatDate(entry.overtimeDate) + " (" + formatDuration(entry.minutes) + ")"
                            };
                        });
                        App.fillSelect($("#overtimeAdjustmentEntry"), items, "Select overtime entry");
                        resolve();
                    })
                    .fail(function () {
                        toast("error", "Failed to load overtime entries.");
                        resolve();
                    });
            });
        }

        function updateEntrySummary() {
            const id = $("#overtimeAdjustmentEntry").val();
            const entry = id ? entryMap[id] : null;
            if (!entry) {
                $("#overtimeAdjustmentEntrySummary").text("Select an overtime entry to see its current minutes.");
                return;
            }
            const adjustment = Number($("#overtimeAdjustmentMinutes").val()) || 0;
            const newMinutes = entry.minutes + adjustment;
            $("#overtimeAdjustmentEntrySummary").html(
                "Employee: <strong>" + App.escapeHtml(entry.employeeName) + "</strong>" +
                " - Date: <strong>" + App.escapeHtml(App.formatDate(entry.overtimeDate)) + "</strong>" +
                " - Type: " + App.escapeHtml(entry.overtimeType) +
                "<br />Current minutes: <strong>" + App.escapeHtml(formatDuration(entry.minutes)) + "</strong>" +
                " - New minutes: <strong>" + App.escapeHtml(formatDuration(Math.max(newMinutes, 0))) + "</strong>"
            );
        }

        function openCreateModal() {
            App.clearFormErrors("#overtimeAdjustmentForm");
            const form = document.getElementById("overtimeAdjustmentForm");
            form.reset();
            $("#overtimeAdjustmentReason").val("");
            $("#overtimeAdjustmentMinutes").val("");
            $("#overtimeAdjustmentEntrySummary").text("Select an overtime entry to see its current minutes.");
            loadEntries().then(function () {
                setSelectValue("#overtimeAdjustmentEntry", "");
                App.openModal($("#overtimeAdjustmentModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") + " on " + App.formatDate(data.overtimeDate);
            $("#deleteOvertimeAdjustmentName").text(name);
            $("#deleteOvertimeAdjustmentError").prop("hidden", true).text("");
            App.openModal($("#deleteOvertimeAdjustmentModal"));
        }

        $("#overtimeAdjustmentFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeAdjustmentReset").on("click", function () {
            setSelectValue("#overtimeAdjustmentEmployee", "");
            setDateValue("#overtimeAdjustmentFromDate", "");
            setDateValue("#overtimeAdjustmentToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeAdjustmentEntry").on("change", updateEntrySummary);
        $("#overtimeAdjustmentMinutes").on("input change", updateEntrySummary);

        $("#overtimeAdjustmentForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#overtimeAdjustmentForm");

            const payload = {
                OvertimeEntryId: $("#overtimeAdjustmentEntry").val(),
                AdjustmentMinutes: $("#overtimeAdjustmentMinutes").val() || 0,
                Reason: $("#overtimeAdjustmentReason").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#overtimeAdjustmentSave").prop("disabled", true);
            $("#overtimeAdjustmentSaveText").text("Applying...");
            ajax({ url: config.createUrl, method: "POST", data: payload })
                .done(function (response) {
                    App.closeModal($("#overtimeAdjustmentModal"));
                    toast("success", response.message || "Overtime adjustment applied.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#overtimeAdjustmentForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to adjust overtime.");
                    } else {
                        toast("error", "Unable to apply the overtime adjustment.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#overtimeAdjustmentSaveText").text("Apply adjustment");
                });
        });

        $("#confirmDeleteOvertimeAdjustment").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteOvertimeAdjustmentError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteOvertimeAdjustmentModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Overtime adjustment reversed.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteOvertimeAdjustmentError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to reverse overtime adjustments.");
                    } else {
                        toast("error", "Unable to reverse the overtime adjustment.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New adjustment</span>",
                className: "cg-btn cg-btn-primary",
                title: "Adjust an overtime entry",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("OvertimeAdjustmentGrid", {
            title: "Overtime Adjustment",
            exportFileName: "overtime-adjustments.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.5,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) + "</div>"
                                : "");
                    }
                },
                {
                    field: "overtimeDate",
                    headerName: "Date",
                    flex: 0.85,
                    minWidth: 110,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "overtimeType",
                    headerName: "Type",
                    flex: 0.75,
                    minWidth: 95,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "adjustmentMinutes",
                    headerName: "Adjustment",
                    flex: 0.85,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const minutes = Number(params.data.adjustmentMinutes) || 0;
                        const tone = minutes < 0 ? "danger" : "success";
                        return App.toneBadge(signedDuration(minutes), tone);
                    }
                },
                {
                    field: "previousMinutes",
                    headerName: "Previous",
                    flex: 0.75,
                    minWidth: 95,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "newMinutes",
                    headerName: "New minutes",
                    flex: 0.8,
                    minWidth: 105,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.6,
                    minWidth: 170,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Adjusted at",
                    flex: 1.05,
                    minWidth: 145,
                    valueFormatter: function (params) {
                        return formatDateTime(params.value);
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.65,
                    minWidth: 90,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = params.data.employeeName || "adjustment";

                        const deleteButton = document.createElement("button");
                        deleteButton.type = "button";
                        deleteButton.className = "icon-btn icon-btn-delete";
                        deleteButton.title = "Reverse overtime adjustment for " + name;
                        deleteButton.setAttribute("aria-label", deleteButton.title);
                        deleteButton.innerHTML = icons.trash;
                        deleteButton.addEventListener("click", function () {
                            openDeleteModal(params.data);
                        });
                        wrap.appendChild(deleteButton);

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
        });
    });
})(window.jQuery);
