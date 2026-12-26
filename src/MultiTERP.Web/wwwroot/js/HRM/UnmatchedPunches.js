/* =========================================================
 * HRM Unmatched Punches Queue
 * Assign employees to unmatched / failed device punches and
 * reprocess them through the device log pipeline.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("UnmatchedPunches.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("unmatchedPunchesPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        let grid = null;
        let lookups = null;
        let lookupsPromise = null;
        let assigning = false;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = new Promise(function (resolve) {
                    ajax({ url: config.lookupsUrl, method: "GET" })
                        .done(function (data) {
                            lookups = data || {};
                            fillDeviceSelect();
                            resolve(lookups);
                        })
                        .fail(function () {
                            lookupsPromise = null;
                            toast("error", "Failed to load queue options.");
                            resolve(null);
                        });
                });
            }

            return lookupsPromise;
        }

        function deviceItems() {
            return ((lookups && lookups.devices) || []).map(function (x) {
                return { id: x.id, name: x.code ? x.name + " (" + x.code + ")" : x.name };
            });
        }

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function fillDeviceSelect() {
            if (!lookups) {
                return;
            }
            const current = $("#unmatchedPunchesFilterDevice").val();
            App.fillSelect($("#unmatchedPunchesFilterDevice"), deviceItems(), "All devices");
            setSelectValue("#unmatchedPunchesFilterDevice", current);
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

        function formatPunch(value) {
            return value ? App.formatDate(value) + " " + App.formatTime(value) : "-";
        }

        function punchLabel(value) {
            return value === "CheckOut" ? "Check out" : (value === "CheckIn" ? "Check in" : (value || "-"));
        }

        function filterParams() {
            const params = {};
            const deviceId = $("#unmatchedPunchesFilterDevice").val();
            const fromDate = $("#unmatchedPunchesFromDate").val();
            const toDate = $("#unmatchedPunchesToDate").val();
            if (deviceId) {
                params.deviceId = deviceId;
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
                    toast("error", "Failed to load unmatched punches.");
                });
        }

        function openAssignModal(data) {
            if (!data || !canUpdate) {
                return;
            }

            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }

                const form = document.getElementById("unmatchedPunchAssignForm");
                form.reset();
                $("#unmatchedPunchAssignId").val(data.id);
                $("#unmatchedPunchAssignDevice").text(data.deviceName || "—");
                $("#unmatchedPunchAssignBiometric").text(data.biometricId || "—");
                $("#unmatchedPunchAssignEmployeeNo").text(data.employeeNo || "—");
                $("#unmatchedPunchAssignPunchTime").text(formatPunch(data.punchTime));
                $("#unmatchedPunchAssignPunchType").text(punchLabel(data.punchType));
                $("#unmatchedPunchAssignReason").text(
                    (data.queueReason || data.processStatus || "—") +
                    (data.errorMessage ? " — " + data.errorMessage : "")
                );
                App.fillSelect($("#unmatchedPunchAssignEmployee"), employeeItems(), "Select employee");
                setSelectValue("#unmatchedPunchAssignEmployee", "");
                $("#unmatchedPunchAssignSaveMapping").prop(
                    "checked",
                    Boolean(data.biometricId) && Boolean(data.queueReason === "Unmatched")
                );
                App.clearFormErrors("#unmatchedPunchAssignForm", "#unmatchedPunchAssignError");
                App.openModal($("#unmatchedPunchAssignModal"));
            });
        }

        $("#unmatchedPunchAssignForm").on("submit", function (event) {
            event.preventDefault();
            if (assigning) {
                return;
            }

            App.clearFormErrors("#unmatchedPunchAssignForm", "#unmatchedPunchAssignError");
            const id = $("#unmatchedPunchAssignId").val();
            const payload = {
                EmployeeId: $("#unmatchedPunchAssignEmployee").val(),
                SaveBiometricMapping: $("#unmatchedPunchAssignSaveMapping").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            assigning = true;
            const $button = $("#unmatchedPunchAssignSave").prop("disabled", true);
            $("#unmatchedPunchAssignSaveText").text("Reprocessing...");

            ajax({
                url: App.makeUrl(config.assignUrl, id),
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    const data = (response && response.data) || {};
                    App.closeModal($("#unmatchedPunchAssignModal"));
                    toast(
                        data.processed ? "success" : "warning",
                        (response && response.message) || data.message || "Punch assigned."
                    );
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(
                            xhr.responseJSON,
                            "#unmatchedPunchAssignForm",
                            "#unmatchedPunchAssignError"
                        );
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to assign punches.");
                    } else {
                        toast("error", "Unable to assign the punch.");
                    }
                })
                .always(function () {
                    assigning = false;
                    $button.prop("disabled", false);
                    $("#unmatchedPunchAssignSaveText").text("Assign & reprocess");
                });
        });

        $("#unmatchedPunchesFilterForm").on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $("#unmatchedPunchesReset").on("click", function () {
            setSelectValue("#unmatchedPunchesFilterDevice", "");
            setDateValue("#unmatchedPunchesFromDate", "");
            setDateValue("#unmatchedPunchesToDate", "");
            if (grid) {
                grid.refresh();
            }
        });

        $("#unmatchedPunchesReprocess").on("click", function () {
            if (!canUpdate) {
                return;
            }
            if (!window.confirm("Reprocess all pending and failed device punches in the current filter range?")) {
                return;
            }

            const params = filterParams();
            const $button = $(this).prop("disabled", true);
            const payload = {
                DeviceId: params.deviceId || null,
                FromDate: params.fromDate || null,
                ToDate: params.toDate || null,
                __RequestVerificationToken: antiForgeryToken
            };

            ajax({ url: config.reprocessUrl, method: "POST", data: payload })
                .done(function (response) {
                    toast("success", (response && response.message) || "Pending punches reprocessed.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to reprocess punches.");
                    } else {
                        toast("error", "Unable to reprocess the punches.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        grid = window.initGrid("UnmatchedPunchesGrid", {
            title: "Unmatched / Failed Punches",
            exportFileName: "unmatched-punches.csv",
            rowData: loadData,
            columnDefs: [
                {
                    field: "punchTime",
                    headerName: "Punch Time",
                    flex: 1.3,
                    minWidth: 165,
                    valueFormatter: function (params) {
                        return formatPunch(params.value);
                    }
                },
                {
                    field: "deviceName",
                    headerName: "Device",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "biometricId",
                    headerName: "Biometric ID",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data && params.data.biometricId
                            ? App.toneBadge(params.data.biometricId, "info")
                            : '<span class="muted">-</span>';
                    }
                },
                {
                    field: "employeeNo",
                    headerName: "Employee No",
                    flex: 1,
                    minWidth: 120,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "punchType",
                    headerName: "Type",
                    flex: 0.8,
                    minWidth: 95,
                    valueGetter: function (params) {
                        return params.data ? punchLabel(params.data.punchType) : "";
                    }
                },
                {
                    field: "queueReason",
                    headerName: "Queue",
                    flex: 0.9,
                    minWidth: 110,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(
                            params.data.queueReason,
                            params.data.queueReason === "Unmatched" ? "warning" : "danger"
                        );
                    }
                },
                {
                    field: "errorMessage",
                    headerName: "Message",
                    flex: 1.8,
                    minWidth: 220,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                App.actionsColumn({
                    canEdit: canUpdate,
                    canDelete: false,
                    editText: "Assign",
                    onEdit: openAssignModal,
                    flex: 0.7,
                    minWidth: 100
                })
            ]
        });

        loadLookups();
    });
})(window.jQuery);
