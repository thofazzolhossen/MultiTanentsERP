/* =========================================================
 * HRM Employee Promotion
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeePromotion.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("EmployeePromotionGrid");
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
                        toast("error", "Failed to load promotion form options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load employee promotions.");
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

            App.fillSelect($("#promotionEmployee"), employeeItems, "Select employee");
            App.fillSelect($("#promotionFromDesignation"), optionItems(lookups.designations), "Not set");
            App.fillSelect($("#promotionToDesignation"), optionItems(lookups.designations), "Select designation");
            App.fillSelect($("#promotionFromJobGrade"), optionItems(lookups.jobGrades), "Not set");
            App.fillSelect($("#promotionToJobGrade"), optionItems(lookups.jobGrades), "Select job grade");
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
            const form = document.getElementById("promotionForm");
            form.reset();
            $("#promotionId").val("");
            setDateValue("#promotionEffectiveDate", App.localTodayIso());
            $(".modal-body select", $("#promotionModal")).each(function () {
                setSelectValue(this, "");
            });
            App.clearFormErrors("#promotionForm");
        }

        function fillFromEmployee(employee) {
            if (!employee) {
                return;
            }

            setSelectValue("#promotionFromDesignation", employee.designationId);
            setSelectValue("#promotionFromJobGrade", employee.jobGradeId);
            $("#promotionPreviousSalary").val(
                employee.monthlySalary === null || employee.monthlySalary === undefined ? "" : employee.monthlySalary
            );
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#promotionModalTitle").text("New employee promotion");
                $("#promotionSaveText").text("Create promotion");
                App.openModal($("#promotionModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillSelects();
                $("#promotionModalTitle").text("Edit employee promotion");
                $("#promotionSaveText").text("Save changes");
                $("#promotionId").val(data.id);
                setSelectValue("#promotionEmployee", data.employeeId);
                setDateValue("#promotionEffectiveDate", App.isoDate(data.effectiveDate));
                setSelectValue("#promotionFromDesignation", data.fromDesignationId);
                setSelectValue("#promotionToDesignation", data.toDesignationId);
                setSelectValue("#promotionFromJobGrade", data.fromJobGradeId);
                setSelectValue("#promotionToJobGrade", data.toJobGradeId);
                $("#promotionPreviousSalary").val(data.previousSalary === null || data.previousSalary === undefined ? "" : data.previousSalary);
                $("#promotionNewSalary").val(data.newSalary === null || data.newSalary === undefined ? "" : data.newSalary);
                $("#promotionReason").val(data.reason || "");
                $("#promotionRemarks").val(data.remarks || "");
                App.openModal($("#promotionModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deletePromotionName").text(data.employeeName || "this employee");
            App.openModal($("#deletePromotionModal"));
        }

        $("#promotionEmployee").on("change", function () {
            if (!$("#promotionId").val()) {
                fillFromEmployee(findEmployee(this.value));
            }
        });

        $("#promotionForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#promotionForm");

            const id = $("#promotionId").val();
            const isEdit = Boolean(id);
            const payload = {
                EmployeeId: $("#promotionEmployee").val(),
                EffectiveDate: $("#promotionEffectiveDate").val(),
                FromDesignationId: $("#promotionFromDesignation").val() || null,
                ToDesignationId: $("#promotionToDesignation").val() || null,
                FromJobGradeId: $("#promotionFromJobGrade").val() || null,
                ToJobGradeId: $("#promotionToJobGrade").val() || null,
                PreviousSalary: $("#promotionPreviousSalary").val() || null,
                NewSalary: $("#promotionNewSalary").val() || null,
                Reason: $("#promotionReason").val(),
                Remarks: $("#promotionRemarks").val(),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#promotionSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#promotionModal"));
                    toast("success", response.message || (isEdit ? "Promotion updated." : "Promotion created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#promotionForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save employee promotions.");
                    } else {
                        toast("error", "Unable to save the employee promotion.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeletePromotion").on("click", function () {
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
                    App.closeModal($("#deletePromotionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Employee promotion deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete employee promotions.");
                    } else {
                        toast("error", "Unable to delete the employee promotion.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        function money(value) {
            if (value === null || value === undefined || value === "") {
                return "-";
            }
            return App.money(value, "USD");
        }

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New promotion</span>",
                className: "cg-btn cg-btn-primary",
                title: "Record an employee promotion",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("EmployeePromotionGrid", {
            title: "Employee Promotions",
            exportFileName: "employee-promotions.csv",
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
                    field: "effectiveDate",
                    headerName: "Effective date",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
                    }
                },
                {
                    field: "toDesignationName",
                    headerName: "Designation",
                    flex: 1.5,
                    minWidth: 170,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.escapeHtml(params.data.fromDesignationName || "-") +
                            " &rarr; <strong>" + App.escapeHtml(params.data.toDesignationName || "-") + "</strong>";
                    }
                },
                {
                    field: "toJobGradeName",
                    headerName: "Job grade",
                    flex: 1.3,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        if (!params.data.fromJobGradeName && !params.data.toJobGradeName) {
                            return "-";
                        }
                        return App.escapeHtml(params.data.fromJobGradeName || "-") +
                            " &rarr; <strong>" + App.escapeHtml(params.data.toJobGradeName || "-") + "</strong>";
                    }
                },
                {
                    field: "newSalary",
                    headerName: "Salary",
                    flex: 1.3,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return App.escapeHtml(money(params.data.previousSalary)) +
                            " &rarr; <strong>" + App.escapeHtml(money(params.data.newSalary)) + "</strong>";
                    }
                },
                {
                    field: "reason",
                    headerName: "Reason",
                    flex: 1.3,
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
