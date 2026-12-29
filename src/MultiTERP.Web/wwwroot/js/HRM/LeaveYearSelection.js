/* =========================================================
 * HRM Leave Year Selection
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveYearSelection.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveYearSelectionGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveYearSelectionFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveYearSelectionForm";

        let grid = null;

        $filterForm.on("submit", function (event) {
            event.preventDefault();
            if (grid) {
                grid.refresh();
            }
        });

        $filterForm.on("globalfilter:reset", function () {
            if (grid) {
                grid.refresh();
            }
        });
        let pendingDelete = null;

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            document.getElementById("leaveYearSelectionForm").reset();
            const year = new Date().getFullYear();
            $("#leaveYearSelectionId").val("");
            $("#leaveYearSelectionYear").val(String(year));
            $("#leaveYearSelectionName").val(String(year));
            setDateValue("#leaveYearSelectionStartDate", year + "-01-01");
            setDateValue("#leaveYearSelectionEndDate", year + "-12-31");
            $("#leaveYearSelectionIsCurrent").prop("checked", false);
            $("#leaveYearSelectionIsClosed").prop("checked", false);
            $("#leaveYearSelectionIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            if (window.HrmOrgScope && typeof window.HrmOrgScope.clearFormScope === "function") {
                window.HrmOrgScope.clearFormScope(formSelector);
            }
            $("#leaveYearSelectionModalTitle").text("New leave year");
            $("#leaveYearSelectionSave").text("Create leave year");
            App.openModal($("#leaveYearSelectionModal"));
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            resetForm();
            $("#leaveYearSelectionModalTitle").text("Edit leave year");
            $("#leaveYearSelectionSave").text("Save changes");
            $("#leaveYearSelectionId").val(data.id);
            $("#leaveYearSelectionYear").val(data.year);
            $("#leaveYearSelectionName").val(data.name || "");
            setDateValue("#leaveYearSelectionStartDate", App.isoDate(data.startDate));
            setDateValue("#leaveYearSelectionEndDate", App.isoDate(data.endDate));
            $("#leaveYearSelectionDescription").val(data.description || "");
            $("#leaveYearSelectionIsCurrent").prop("checked", data.isCurrent === true);
            $("#leaveYearSelectionIsClosed").prop("checked", data.isClosed === true);
            $("#leaveYearSelectionIsActive").prop("checked", data.isActive === true);
            if (window.HrmOrgScope && typeof window.HrmOrgScope.setFormScope === "function") {
                window.HrmOrgScope.setFormScope(formSelector, {
                    branchId: data.branchId || null,
                    departmentId: data.departmentId || null,
                    sectionId: data.sectionId || null
                });
            }
            App.openModal($("#leaveYearSelectionModal"));
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveYearSelectionName").text(data.name || String(data.year || "this leave year"));
            $("#deleteLeaveYearSelectionError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveYearSelectionModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveYearSelectionId").val();
            const isEdit = Boolean(id);
            const payload = {
                Year: $("#leaveYearSelectionYear").val() || 0,
                Name: $("#leaveYearSelectionName").val(),
                StartDate: $("#leaveYearSelectionStartDate").val(),
                EndDate: $("#leaveYearSelectionEndDate").val(),
                Description: $("#leaveYearSelectionDescription").val(),
                IsCurrent: $("#leaveYearSelectionIsCurrent").is(":checked"),
                IsClosed: $("#leaveYearSelectionIsClosed").is(":checked"),
                IsActive: $("#leaveYearSelectionIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveYearSelectionSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveYearSelectionModal"));
                    toast("success", response.message || (isEdit ? "Leave year updated." : "Leave year created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave years.");
                    } else {
                        toast("error", "Unable to save the leave year.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveYearSelection").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveYearSelectionError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveYearSelectionModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave year deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveYearSelectionError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave years.");
                    } else {
                        toast("error", "Unable to delete the leave year.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New leave year</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave year",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveYearSelectionGrid", {
            title: "Leave Years",
            exportFileName: "leave-years.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load leave years.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                { field: "year", headerName: "Year", flex: 0.5, minWidth: 80 },
                {
                    field: "name",
                    headerName: "Name",
                    flex: 1.3,
                    minWidth: 150,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const desc = params.data.description
                            ? '<div class="muted">' + App.escapeHtml(params.data.description) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>" + desc;
                    }
                },
                {
                    field: "startDate",
                    headerName: "Start date",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "endDate",
                    headerName: "End date",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) { return App.formatDate(params.value); }
                },
                {
                    field: "isCurrent",
                    headerName: "Current",
                    flex: 0.65,
                    minWidth: 90,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.isCurrent, "Current", "No") : "";
                    }
                },
                {
                    field: "isClosed",
                    headerName: "Closed",
                    flex: 0.65,
                    minWidth: 90,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.isClosed, "Closed", "Open") : "";
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.65,
                    minWidth: 90,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.statusBadge(params.data.isActive) : "";
                    }
                },
                App.actionsColumn({
                    canUpdate: canUpdate,
                    canDelete: canDelete,
                    onEdit: openEditModal,
                    onDelete: openDeleteModal,
                    nameGetter: function (data) { return data.name || "leave year"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);