/* =========================================================
 * HRM Employee Termination
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeTermination.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeTerminationGrid");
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
        let lookups = null;
        let lookupsPromise = null;
        let pendingDelete = null;

        function loadLookups() {
            if (lookups) {
                return Promise.resolve(lookups);
            }

            if (!lookupsPromise) {
                lookupsPromise = ajax({ url: config.lookupsUrl, method: "GET" })
                    .then(function (data) {
                        lookups = data || {};
                        return lookups;
                    })
                    .fail(function () {
                        lookupsPromise = null;
                        toast("error", "Failed to load termination form options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee terminations.");
                });
        }

        function fillEmployeeSelect() {
            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
            App.fillSelect($("#terminationEmployee"), employeeItems, "Select employee");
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

        function resetForm() {
            const form = document.getElementById("terminationForm");
            form.reset();
            $("#terminationId").val("");
            setDateValue("#terminationDate", App.localTodayIso());
            setSelectValue("#terminationEmployee", "");
            setSelectValue("#terminationType", "Termination");
            $("#terminationEligible").prop("checked", false);
            App.clearFormErrors("#terminationForm");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillEmployeeSelect();
                $("#terminationModalTitle").text("New employee termination");
                $("#terminationSaveText").text("Record termination");
                App.openModal($("#terminationModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillEmployeeSelect();
                $("#terminationModalTitle").text("Edit employee termination");
                $("#terminationSaveText").text("Save changes");
                $("#terminationId").val(data.id);
                setSelectValue("#terminationEmployee", data.employeeId);
                setSelectValue("#terminationType", data.terminationType || "Termination");
                setDateValue("#terminationDate", App.isoDate(data.terminationDate));
                $("#terminationReason").val(data.reason || "");
                $("#terminationEligible").prop("checked", data.isEligibleForRehire === true);
                $("#terminationRemarks").val(data.remarks || "");
                App.openModal($("#terminationModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteTerminationName").text(data.employeeName || "this employee");
            App.openModal($("#deleteTerminationModal"));
        }

        $("#terminationForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#terminationForm");

            const id = $("#terminationId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#terminationEmployee").val(),
                TerminationType: $("#terminationType").val(),
                TerminationDate: $("#terminationDate").val(),
                Reason: $("#terminationReason").val(),
                IsEligibleForRehire: $("#terminationEligible").is(":checked"),
                Remarks: $("#terminationRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#terminationSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#terminationModal"));
                    toast("success", response.message || (isEdit ? "Termination updated." : "Termination recorded."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#terminationForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employee terminations.");
                    } else {
                        toast("error", "Unable to save the employee termination.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteTermination").on("click", function () {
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
                    App.closeModal($("#deleteTerminationModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee termination deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employee terminations.");
                    } else {
                        toast("error", "Unable to delete the employee termination.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const typeTones = {
            Termination: "danger",
            Resignation: "warning",
            Retirement: "info",
            "Contract End": "muted"
        };

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New termination</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record an employee termination",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeTerminationGrid", {
            title: "Employee Terminations",
            exportFileName: "employee-terminations.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "employeeName",
                    headerName: "Employee",
                    flex: 1.8,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.employeeName) + "</strong>" +
                            '<div class="muted">' + App.escapeHtml(params.data.employeeNo || "") + "</div>";
                    }
                },
                {
                    field: "terminationType",
                    headerName: "Type",
                    flex: 1,
                    minWidth: 130,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.toneBadge(params.value, typeTones[params.value] || "muted");
                    }
                },
                {
                    field: "terminationDate",
                    headerName: "Termination date",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.8,
                    minWidth: 190,
                    valueFormatter: function (params) {
                        return params.value || "-";
                    }
                },
                {
                    field: "isEligibleForRehire",
                    headerName: "Rehire",
                    flex: 0.9,
                    minWidth: 110,
                    filter: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return params.value
                            ? '<span class="badge badge-tenant">Eligible</span>'
                            : '<span class="badge badge-muted">Not eligible</span>';
                    }
                },
                {
                    field: "creationTime",
                    headerName: "Created",
                    flex: 1.1,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return App.dateTime(params.value);
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    flex: 0.8,
                    minWidth: 120
                })
            ]
        });
    });
})(window.jQuery);
