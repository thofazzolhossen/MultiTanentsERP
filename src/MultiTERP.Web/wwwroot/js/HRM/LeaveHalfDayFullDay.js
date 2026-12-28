/* =========================================================
 * HRM Leave Half-Day / Full-Day
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveHalfDayFullDay.js requires jQuery.");
        return;
    }

    function sessionLabel(session) {
        const labels = { FirstHalf: "First half", SecondHalf: "Second half" };
        return labels[session] || session || "-";
    }

    $(function () {
        const gridElement = document.getElementById("LeaveHalfDayFullDayGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveHalfDayFullDayFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveHalfDayFullDayForm";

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

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function resetForm() {
            document.getElementById("leaveHalfDayFullDayForm").reset();
            $("#leaveHalfDayFullDayId").val("");
            setSelectValue("#leaveHalfDayFullDaySession", "");
            $("#leaveHalfDayFullDayValue").val("1");
            $("#leaveHalfDayFullDayIsHalfDay").prop("checked", false);
            $("#leaveHalfDayFullDayIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            resetForm();
            $("#leaveHalfDayFullDayModalTitle").text("New leave day type");
            $("#leaveHalfDayFullDaySave").text("Create option");
            App.openModal($("#leaveHalfDayFullDayModal"));
        }

        function openEditModal(data) {
            if (!data) {
                return;
            }
            resetForm();
            $("#leaveHalfDayFullDayModalTitle").text("Edit leave day type");
            $("#leaveHalfDayFullDaySave").text("Save changes");
            $("#leaveHalfDayFullDayId").val(data.id);
            $("#leaveHalfDayFullDayName").val(data.name || "");
            $("#leaveHalfDayFullDayCode").val(data.code || "");
            setSelectValue("#leaveHalfDayFullDaySession", data.session || "");
            $("#leaveHalfDayFullDayValue").val(data.dayValue);
            $("#leaveHalfDayFullDayDescription").val(data.description || "");
            $("#leaveHalfDayFullDayIsHalfDay").prop("checked", data.isHalfDay === true);
            $("#leaveHalfDayFullDayIsActive").prop("checked", data.isActive === true);
            App.openModal($("#leaveHalfDayFullDayModal"));
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveHalfDayFullDayName").text(data.name || "this leave day type");
            $("#deleteLeaveHalfDayFullDayError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveHalfDayFullDayModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveHalfDayFullDayId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveHalfDayFullDayName").val(),
                Code: $("#leaveHalfDayFullDayCode").val(),
                IsHalfDay: $("#leaveHalfDayFullDayIsHalfDay").is(":checked"),
                Session: $("#leaveHalfDayFullDaySession").val() || null,
                DayValue: $("#leaveHalfDayFullDayValue").val() || 0,
                Description: $("#leaveHalfDayFullDayDescription").val(),
                IsActive: $("#leaveHalfDayFullDayIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveHalfDayFullDaySave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveHalfDayFullDayModal"));
                    toast("success", response.message || (isEdit ? "Leave day type updated." : "Leave day type created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leave day types.");
                    } else {
                        toast("error", "Unable to save the leave day type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveHalfDayFullDay").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveHalfDayFullDayError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveHalfDayFullDayModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Leave day type deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveHalfDayFullDayError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leave day types.");
                    } else {
                        toast("error", "Unable to delete the leave day type.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New day type</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a leave day type",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveHalfDayFullDayGrid", {
            title: "Half-Day / Full-Day Options",
            exportFileName: "leave-day-types.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load leave day types.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Option",
                    flex: 1.4,
                    minWidth: 160,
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
                { field: "code", headerName: "Code", flex: 0.7, minWidth: 90 },
                {
                    field: "isHalfDay",
                    headerName: "Day kind",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data
                            ? (params.data.isHalfDay
                                ? App.toneBadge("Half day", "warning")
                                : App.toneBadge("Full day", "info"))
                            : "";
                    }
                },
                {
                    field: "session",
                    headerName: "Session",
                    flex: 0.8,
                    minWidth: 110,
                    valueFormatter: function (params) { return sessionLabel(params.value); }
                },
                {
                    field: "dayValue",
                    headerName: "Day value",
                    flex: 0.7,
                    minWidth: 95,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day"; }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.7,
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
                    nameGetter: function (data) { return data.name || "leave day type"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);