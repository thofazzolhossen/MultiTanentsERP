/* =========================================================
 * HRM Overtime Entry
 * Manual overtime entry management.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("OvertimeEntry.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("OvertimeEntryGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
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

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#overtimeEntryEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#overtimeEntryFormEmployee"), employeeItems(), "Select employee");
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
                return "-";
            }
            const hours = Math.floor(total / 60);
            const minutes = total % 60;
            if (hours > 0) {
                return hours + "h" + (minutes > 0 ? " " + minutes + "m" : "");
            }
            return minutes + "m";
        }

        function typeLabels() {
            return {
                Weekday: "Weekday",
                Weekend: "Weekend",
                Holiday: "Holiday"
            };
        }

        function sourceLabels() {
            return {
                Manual: "Manual",
                Request: "Request"
            };
        }

        function filterParams() {
            const params = {};
            const employeeId = $("#overtimeEntryEmployee").val();
            const fromDate = $("#overtimeEntryFromDate").val();
            const toDate = $("#overtimeEntryToDate").val();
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
                    toast("error", "Failed to load overtime entries.");
                });
        }

        function resetForm() {
            const form = document.getElementById("overtimeEntryForm");
            form.reset();
            $("#overtimeEntryId").val("");
            setSelectValue("#overtimeEntryFormEmployee", "");
            setDateValue("#overtimeEntryDate", App.localTodayIso());
            setSelectValue("#overtimeEntryType", "Weekday");
            $("#overtimeEntryMinutes").val("60");
            $("#overtimeEntryRemarks").val("");
            App.clearFormErrors("#overtimeEntryForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#overtimeEntryModalTitle").text("New overtime entry");
                $("#overtimeEntrySaveText").text("Save entry");
                App.openModal($("#overtimeEntryModal"));
            });
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }

            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#overtimeEntryModalTitle").text("Edit overtime entry");
                $("#overtimeEntrySaveText").text("Save changes");
                $("#overtimeEntryId").val(data.id);
                setSelectValue("#overtimeEntryFormEmployee", data.employeeId);
                setDateValue("#overtimeEntryDate", App.isoDate(data.overtimeDate));
                setSelectValue("#overtimeEntryType", data.overtimeType || "Weekday");
                $("#overtimeEntryMinutes").val(data.minutes);
                $("#overtimeEntryRemarks").val(data.remarks || "");
                App.openModal($("#overtimeEntryModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.employeeName || "this employee") +
                " on " + App.formatDate(data.overtimeDate);
            $("#deleteOvertimeEntryName").text(name);
            $("#deleteOvertimeEntryError").prop("hidden", true).text("");
            App.openModal($("#deleteOvertimeEntryModal"));
        }

        $("#overtimeEntryFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeEntryReset").on("click", function () {
            setSelectValue("#overtimeEntryEmployee", "");
            setDateValue("#overtimeEntryFromDate", "");
            setDateValue("#overtimeEntryToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#overtimeEntryForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#overtimeEntryForm");

            const id = $("#overtimeEntryId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#overtimeEntryFormEmployee").val(),
                OvertimeDate: $("#overtimeEntryDate").val(),
                OvertimeType: $("#overtimeEntryType").val(),
                Minutes: $("#overtimeEntryMinutes").val() || 0,
                Remarks: $("#overtimeEntryRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#overtimeEntrySave").prop("disabled", true);
            $("#overtimeEntrySaveText").text("Saving...");
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#overtimeEntryModal"));
                    toast("success", response.message || (isEdit ? "Overtime entry updated." : "Overtime entry created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#overtimeEntryForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save overtime entries.");
                    } else {
                        toast("error", "Unable to save the overtime entry.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#overtimeEntrySaveText").text(isEdit ? "Save changes" : "Save entry");
                });
        });

        $("#confirmDeleteOvertimeEntry").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteOvertimeEntryError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteOvertimeEntryModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Overtime entry deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteOvertimeEntryError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete overtime entries.");
                    } else {
                        toast("error", "Unable to delete the overtime entry.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New entry</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record a manual overtime entry",
                onClick: openCreateModal
            });
        }

        const typeMap = typeLabels();
        const sourceMap = sourceLabels();

        grid = window.initGrid("OvertimeEntryGrid", {
            title: "Overtime Entry",
            exportFileName: "overtime-entries.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.6,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) +
                                  (params.data.departmentName ? " - " + App.escapeHtml(params.data.departmentName) : "") +
                                  "</div>"
                                : "");
                    }
                },
                {
                    field: "overtimeDate",
                    headerName: "Date",
                    flex: 0.9,
                    minWidth: 115,
                    valueFormatter: function (params) {
                        return App.formatDate(params.value);
                    }
                },
                {
                    field: "overtimeType",
                    headerName: "Type",
                    flex: 0.8,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.toneBadge(typeMap[params.data.overtimeType] || params.data.overtimeType || "-", "info")
                            : "";
                    }
                },
                {
                    field: "minutes",
                    headerName: "Minutes",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return formatDuration(params.value);
                    }
                },
                {
                    field: "source",
                    headerName: "Source",
                    flex: 0.8,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        return params.data
                            ? App.toneBadge(sourceMap[params.data.source] || params.data.source || "-", "muted")
                            : "";
                    }
                },
                {
                    field: "isCalculated",
                    headerName: "Payable",
                    flex: 0.95,
                    minWidth: 125,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!params.data.isCalculated) {
                            return App.toneBadge("Not calculated", "warning");
                        }
                        return App.toneBadge(formatDuration(params.data.payableMinutes) + " x" + params.data.rateMultiplier, "success");
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.4,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.7,
                    minWidth: 105,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";
                        const name = params.data.employeeName || "entry";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit overtime entry for " + name;
                            editButton.setAttribute("aria-label", editButton.title);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditModal(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete overtime entry for " + name;
                            deleteButton.setAttribute("aria-label", deleteButton.title);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        return wrap;
                    }
                }
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            fillModalSelects();
        });
    });
})(window.jQuery);
