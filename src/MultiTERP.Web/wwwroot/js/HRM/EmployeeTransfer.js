/* =========================================================
 * HRM Employee Transfer
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeTransfer.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeeTransferGrid");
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
                        toast("error", "Failed to load transfer form options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee transfers.");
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

        function fillSelects() {
            const employeeItems = (lookups.employees || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });

            App.fillSelect($("#transferEmployee"), employeeItems, "Select employee");
            App.fillSelect($("#transferFromBranch"), optionItems(lookups.branches), "Not set");
            App.fillSelect($("#transferToBranch"), optionItems(lookups.branches), "No change");
            App.fillSelect($("#transferFromDepartment"), optionItems(lookups.departments), "Not set");
            App.fillSelect($("#transferToDepartment"), optionItems(lookups.departments), "No change");
            App.fillSelect($("#transferFromSection"), optionItems(lookups.sections), "Not set");
            App.fillSelect($("#transferToSection"), optionItems(lookups.sections), "No change");
            App.fillSelect($("#transferFromDesignation"), optionItems(lookups.designations), "Not set");
            App.fillSelect($("#transferToDesignation"), optionItems(lookups.designations), "No change");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function findEmployee(id) {
            return (lookups.employees || []).find(function (e) {
                return e.id === id;
            }) || null;
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("transferForm");
            form.reset();
            $("#transferId").val("");
            setDateValue("#transferDate", App.localTodayIso());
            $(".modal-body select", $("#transferModal")).each(function () {
                setSelectValue(this, "");
            });
            App.clearFormErrors("#transferForm");
        }

        function fillFromEmployee(employee) {
            if (!employee) {
                return;
            }

            setSelectValue("#transferFromBranch", employee.branchId);
            setSelectValue("#transferFromDepartment", employee.departmentId);
            setSelectValue("#transferFromSection", employee.sectionId);
            setSelectValue("#transferFromDesignation", employee.designationId);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#transferModalTitle").text("New employee transfer");
                $("#transferSaveText").text("Create transfer");
                App.openModal($("#transferModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#transferModalTitle").text("Edit employee transfer");
                $("#transferSaveText").text("Save changes");
                $("#transferId").val(data.id);
                setSelectValue("#transferEmployee", data.employeeId);
                setDateValue("#transferDate", App.isoDate(data.transferDate));
                setSelectValue("#transferFromBranch", data.fromBranchId);
                setSelectValue("#transferToBranch", data.toBranchId);
                setSelectValue("#transferFromDepartment", data.fromDepartmentId);
                setSelectValue("#transferToDepartment", data.toDepartmentId);
                setSelectValue("#transferFromSection", data.fromSectionId);
                setSelectValue("#transferToSection", data.toSectionId);
                setSelectValue("#transferFromDesignation", data.fromDesignationId);
                setSelectValue("#transferToDesignation", data.toDesignationId);
                $("#transferReason").val(data.reason || "");
                $("#transferRemarks").val(data.remarks || "");
                App.openModal($("#transferModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteTransferName").text(data.employeeName || "this employee");
            App.openModal($("#deleteTransferModal"));
        }

        $("#transferEmployee").on("change", function () {
            if (!$("#transferId").val()) {
                fillFromEmployee(findEmployee(this.value));
            }
        });

        $("#transferForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#transferForm");

            const id = $("#transferId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#transferEmployee").val(),
                TransferDate: $("#transferDate").val(),
                FromBranchId: $("#transferFromBranch").val() || null,
                ToBranchId: $("#transferToBranch").val() || null,
                FromDepartmentId: $("#transferFromDepartment").val() || null,
                ToDepartmentId: $("#transferToDepartment").val() || null,
                FromSectionId: $("#transferFromSection").val() || null,
                ToSectionId: $("#transferToSection").val() || null,
                FromDesignationId: $("#transferFromDesignation").val() || null,
                ToDesignationId: $("#transferToDesignation").val() || null,
                Reason: $("#transferReason").val(),
                Remarks: $("#transferRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#transferSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#transferModal"));
                    toast("success", response.message || (isEdit ? "Transfer updated." : "Transfer created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#transferForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employee transfers.");
                    } else {
                        toast("error", "Unable to save the employee transfer.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteTransfer").on("click", function () {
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
                    App.closeModal($("#deleteTransferModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee transfer deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employee transfers.");
                    } else {
                        toast("error", "Unable to delete the employee transfer.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function transitionCell(fromName, toName) {
            if (!fromName && !toName) {
                return "-";
            }
            return App.escapeHtml(fromName || "-") + " &rarr; <strong>" + App.escapeHtml(toName || "-") + "</strong>";
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New transfer</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record an employee transfer",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeeTransferGrid", {
            title: "Employee Transfers",
            exportFileName: "employee-transfers.csv",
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
                    field: "transferDate",
                    headerName: "Transfer date",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
                    }
                },
                {
                    headerName: "Branch",
                    flex: 1.5,
                    minWidth: 170,
                    colId: "branch",
                    valueGetter: function (params) {
                        return (params.data.fromBranchName || "") + "|" + (params.data.toBranchName || "");
                    },
                    cellRenderer: function (params) {
                        return params.data ? transitionCell(params.data.fromBranchName, params.data.toBranchName) : "";
                    }
                },
                {
                    headerName: "Department / Section",
                    flex: 1.6,
                    minWidth: 190,
                    colId: "department",
                    valueGetter: function (params) {
                        return [params.data.fromDepartmentName, params.data.toDepartmentName,
                            params.data.fromSectionName, params.data.toSectionName].filter(Boolean).join(" ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const dept = transitionCell(params.data.fromDepartmentName, params.data.toDepartmentName);
                        const section = params.data.fromSectionName || params.data.toSectionName
                            ? '<div class="muted">' + transitionCell(params.data.fromSectionName, params.data.toSectionName) + "</div>"
                            : "";
                        return dept + section;
                    }
                },
                {
                    headerName: "Designation",
                    flex: 1.5,
                    minWidth: 170,
                    colId: "designation",
                    valueGetter: function (params) {
                        return (params.data.fromDesignationName || "") + "|" + (params.data.toDesignationName || "");
                    },
                    cellRenderer: function (params) {
                        return params.data ? transitionCell(params.data.fromDesignationName, params.data.toDesignationName) : "";
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.4,
                    minWidth: 160,
                    valueFormatter: function (params) {
                        return params.value || "-";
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
