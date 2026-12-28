/* =========================================================
 * HRM Leave Approval Level
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveApprovalLevel.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveApprovalLevelGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveApprovalLevelFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveApprovalLevelForm";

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
                            toast("error", "Failed to load leave policies.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function policyItems() {
            return ((lookups && lookups.leavePolicies) || []).map(function (p) {
                return { id: p.id, name: p.name + (p.code ? " (" + p.code + ")" : "") };
            });
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveApprovalLevelPolicy"), policyItems(), "Select leave policy");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function resetForm() {
            document.getElementById("leaveApprovalLevelForm").reset();
            $("#leaveApprovalLevelId").val("");
            setSelectValue("#leaveApprovalLevelPolicy", "");
            $("#leaveApprovalLevelNumber").val("1");
            $("#leaveApprovalLevelIsMandatory").prop("checked", true);
            $("#leaveApprovalLevelIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveApprovalLevelModalTitle").text("New approval level");
                $("#leaveApprovalLevelSave").text("Create level");
                App.openModal($("#leaveApprovalLevelModal"));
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
                $("#leaveApprovalLevelModalTitle").text("Edit approval level");
                $("#leaveApprovalLevelSave").text("Save changes");
                $("#leaveApprovalLevelId").val(data.id);
                setSelectValue("#leaveApprovalLevelPolicy", data.leavePolicyId);
                $("#leaveApprovalLevelNumber").val(data.levelNumber);
                $("#leaveApprovalLevelRole").val(data.approverRole || "");
                $("#leaveApprovalLevelDescription").val(data.description || "");
                $("#leaveApprovalLevelIsMandatory").prop("checked", data.isMandatory === true);
                $("#leaveApprovalLevelIsActive").prop("checked", data.isActive === true);
                App.openModal($("#leaveApprovalLevelModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            const name = (data.leavePolicyName || "policy") + " - Level " + data.levelNumber;
            $("#deleteLeaveApprovalLevelName").text(name);
            $("#deleteLeaveApprovalLevelError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveApprovalLevelModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveApprovalLevelId").val();
            const isEdit = Boolean(id);
            const payload = {
                LeavePolicyId: $("#leaveApprovalLevelPolicy").val(),
                LevelNumber: $("#leaveApprovalLevelNumber").val() || 0,
                ApproverRole: $("#leaveApprovalLevelRole").val(),
                Description: $("#leaveApprovalLevelDescription").val(),
                IsMandatory: $("#leaveApprovalLevelIsMandatory").is(":checked"),
                IsActive: $("#leaveApprovalLevelIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveApprovalLevelSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveApprovalLevelModal"));
                    toast("success", response.message || (isEdit ? "Approval level updated." : "Approval level created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save approval levels.");
                    } else {
                        toast("error", "Unable to save the approval level.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveApprovalLevel").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveApprovalLevelError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveApprovalLevelModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Approval level deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveApprovalLevelError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete approval levels.");
                    } else {
                        toast("error", "Unable to delete the approval level.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New level</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create an approval level",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveApprovalLevelGrid", {
            title: "Leave Approval Levels",
            exportFileName: "leave-approval-levels.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load approval levels.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "leavePolicyName",
                    headerName: "Leave policy",
                    flex: 1.4,
                    minWidth: 160,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const type = params.data.leaveTypeName
                            ? '<div class="muted">' + App.escapeHtml(params.data.leaveTypeName) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.leavePolicyName) + "</strong>" + type;
                    }
                },
                {
                    field: "levelNumber",
                    headerName: "Level",
                    flex: 0.55,
                    minWidth: 80,
                    valueFormatter: function (params) { return "Level " + params.value; }
                },
                { field: "approverRole", headerName: "Approver role", flex: 1, minWidth: 130 },
                {
                    field: "isMandatory",
                    headerName: "Mandatory",
                    flex: 0.7,
                    minWidth: 100,
                    filter: false,
                    cellRenderer: function (params) {
                        return params.data ? App.boolBadge(params.data.isMandatory, "Mandatory", "Optional") : "";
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
                    nameGetter: function (data) {
                        return (data.leavePolicyName || "policy") + " level " + data.levelNumber;
                    }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);