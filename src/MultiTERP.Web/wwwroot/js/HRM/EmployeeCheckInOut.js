/* =========================================================
 * HRM Employee Check In / Check Out
 * Single-page punch CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeCheckInOut.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeCheckInOutGrid");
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

        function optionItems(items) {
            return (items || []).map(function (x) {
                return {
                    id: x.id,
                    name: x.code ? x.name + " (" + x.code + ")" : x.name
                };
            });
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

        function setDateTimeValue(selector, value) {
            $(selector).val(value ? String(value).slice(0, 16) : "");
        }

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function applyDefaultDates() {
            setDateValue("#employeeCheckInOutFromDate", monthStartIso());
            setDateValue("#employeeCheckInOutToDate", App.localTodayIso());
        }

        function nowLocalInput() {
            const now = new Date();
            return App.localTodayIso() + "T" + App.pad2(now.getHours()) + ":" + App.pad2(now.getMinutes());
        }

        function fillFilterSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#employeeCheckInOutFilterEmployee"), employeeItems(), "All employees");
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#employeeCheckInOutEmployee"), employeeItems(), "Select employee");
            App.fillSelect($("#employeeCheckInOutDevice"), optionItems(lookups.devices), "No device");
            App.fillSelect($("#employeeCheckInOutLocation"), optionItems(lookups.locations), "No location");
        }

        function filterParams() {
            const params = {};
            const employeeId = $("#employeeCheckInOutFilterEmployee").val();
            const fromDate = $("#employeeCheckInOutFromDate").val();
            const toDate = $("#employeeCheckInOutToDate").val();
            const punchType = $("#employeeCheckInOutFilterPunchType").val();

            if (employeeId) {
                params.employeeId = employeeId;
            }
            if (fromDate) {
                params.fromDate = fromDate;
            }
            if (toDate) {
                params.toDate = toDate;
            }
            if (punchType) {
                params.punchType = punchType;
            }

            return params;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET", data: filterParams() })
                .fail(function () {
                    toast("error", "Failed to load employee punches.");
                });
        }

        const punchLabels = {
            CheckIn: "Check in",
            CheckOut: "Check out"
        };

        const punchTones = {
            CheckIn: "success",
            CheckOut: "info"
        };

        const sourceLabels = {
            Manual: "Manual",
            Biometric: "Biometric",
            Mobile: "Mobile",
            Import: "Import",
            Bulk: "Bulk",
            DeviceLog: "Device log",
            Regularization: "Regularization",
            Correction: "Correction"
        };

        function punchLabel(value) {
            return punchLabels[value] || value || "-";
        }

        function sourceLabel(value) {
            return sourceLabels[value] || value || "—";
        }

        function formatPunch(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "—";
        }

        function resetForm() {
            const form = document.getElementById("employeeCheckInOutForm");
            form.reset();
            fillModalSelects();
            $("#employeeCheckInOutId").val("");
            setSelectValue("#employeeCheckInOutEmployee", "");
            setDateTimeValue("#employeeCheckInOutPunchTime", nowLocalInput());
            setSelectValue("#employeeCheckInOutPunchType", "CheckIn");
            setSelectValue("#employeeCheckInOutSource", "Manual");
            setSelectValue("#employeeCheckInOutDevice", "");
            setSelectValue("#employeeCheckInOutLocation", "");
            $("#employeeCheckInOutRemarks").val("");
            App.clearFormErrors("#employeeCheckInOutForm", "#employeeCheckInOutFormError");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                $("#employeeCheckInOutModalTitle").text("New punch");
                $("#employeeCheckInOutSaveText").text("Save punch");
                App.openModal($("#employeeCheckInOutModal"));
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
                $("#employeeCheckInOutModalTitle").text("Edit punch");
                $("#employeeCheckInOutSaveText").text("Save changes");
                $("#employeeCheckInOutId").val(data.id);
                setSelectValue("#employeeCheckInOutEmployee", data.employeeId || "");
                setDateTimeValue("#employeeCheckInOutPunchTime", data.punchTime);
                setSelectValue("#employeeCheckInOutPunchType", data.punchType || "CheckIn");
                setSelectValue("#employeeCheckInOutSource", data.source || "Manual");
                setSelectValue("#employeeCheckInOutDevice", data.deviceId || "");
                setSelectValue("#employeeCheckInOutLocation", data.locationId || "");
                $("#employeeCheckInOutRemarks").val(data.remarks || "");
                App.openModal($("#employeeCheckInOutModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }

            pendingDelete = data;
            const name = (data.employeeName || "this employee") +
                " (" + punchLabel(data.punchType) + " " + formatPunch(data.punchTime) + ")";
            $("#deleteEmployeeCheckInOutName").text(name);
            $("#deleteEmployeeCheckInOutError").prop("hidden", true).text("");
            App.openModal($("#deleteEmployeeCheckInOutModal"));
        }

        $("#employeeCheckInOutFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#employeeCheckInOutReset").on("click", function () {
            applyDefaultDates();
            setSelectValue("#employeeCheckInOutFilterEmployee", "");
            setSelectValue("#employeeCheckInOutFilterPunchType", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#employeeCheckInOutForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#employeeCheckInOutForm", "#employeeCheckInOutFormError");

            const id = $("#employeeCheckInOutId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#employeeCheckInOutEmployee").val(),
                PunchTime: $("#employeeCheckInOutPunchTime").val(),
                PunchType: $("#employeeCheckInOutPunchType").val(),
                Source: $("#employeeCheckInOutSource").val(),
                DeviceId: $("#employeeCheckInOutDevice").val() || null,
                LocationId: $("#employeeCheckInOutLocation").val() || null,
                Remarks: $("#employeeCheckInOutRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#employeeCheckInOutSave").prop("disabled", true);
            $("#employeeCheckInOutSaveText").text("Saving...");

            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#employeeCheckInOutModal"));
                    toast("success", response.message || (isEdit ? "Punch updated." : "Punch recorded."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#employeeCheckInOutForm", "#employeeCheckInOutFormError");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save punches.");
                    } else {
                        toast("error", "Unable to save the punch.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                    $("#employeeCheckInOutSaveText").text(isEdit ? "Save changes" : "Save punch");
                });
        });

        $("#confirmDeleteEmployeeCheckInOut").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteEmployeeCheckInOutError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteEmployeeCheckInOutModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Punch deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteEmployeeCheckInOutError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete punches.");
                    } else {
                        toast("error", "Unable to delete the punch.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        applyDefaultDates();

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New punch</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record an employee punch",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeCheckInOutGrid", {
            title: "Employee Check In / Check Out",
            exportFileName: "employee-punches.csv",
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
                        return "<strong>" + App.escapeHtml(params.data.employeeName || "Employee") + "</strong>" +
                            (params.data.employeeNo
                                ? '<div class="muted">' + App.escapeHtml(params.data.employeeNo) + "</div>"
                                : "");
                    }
                },
                {
                    field: "punchTime",
                    headerName: "Punch time",
                    flex: 1.4,
                    minWidth: 170,
                    valueFormatter: function (params) {
                        return formatPunch(params.value);
                    }
                },
                {
                    field: "punchType",
                    headerName: "Type",
                    flex: 0.9,
                    minWidth: 105,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(
                            punchLabel(params.data.punchType),
                            punchTones[params.data.punchType] || "muted"
                        );
                    }
                },
                {
                    field: "source",
                    headerName: "Source",
                    flex: 0.9,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return sourceLabel(params.value);
                    }
                },
                {
                    field: "deviceName",
                    headerName: "Device",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    field: "locationName",
                    headerName: "Location",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                {
                    field: "remarks",
                    headerName: "Remarks",
                    flex: 1.5,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "—";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (row) {
                        return row.employeeName || "punch";
                    },
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });

        loadLookups().then(function () {
            fillFilterSelects();
            fillModalSelects();
        });
    });
})(window.jQuery);
