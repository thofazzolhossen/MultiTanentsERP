/* =========================================================
 * HRM Leave Carry Forward Rule
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveCarryForwardRule.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveCarryForwardRuleGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveCarryForwardRuleFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveCarryForwardRuleForm";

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
                            toast("error", "Failed to load leave types.");
                            resolve(null);
                        });
                });
            }
            return lookupsPromise;
        }

        function typeItems() {
            return ((lookups && lookups.leaveTypes) || []).map(function (t) {
                return { id: t.id, name: t.name + (t.code ? " (" + t.code + ")" : "") };
            });
        }

        function fillModalSelects() {
            if (!lookups) {
                return;
            }
            App.fillSelect($("#leaveCarryForwardRuleLeaveType"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function resetForm() {
            document.getElementById("leaveCarryForwardRuleForm").reset();
            $("#leaveCarryForwardRuleId").val("");
            setSelectValue("#leaveCarryForwardRuleLeaveType", "");
            $("#leaveCarryForwardRuleMaxDays").val("5");
            $("#leaveCarryForwardRuleExpiryMonths").val("6");
            $("#leaveCarryForwardRuleIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveCarryForwardRuleModalTitle").text("New carry-forward rule");
                $("#leaveCarryForwardRuleSave").text("Create rule");
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.clearFormScope($("#leaveCarryForwardRuleForm"));
                }
                App.openModal($("#leaveCarryForwardRuleModal"));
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
                $("#leaveCarryForwardRuleModalTitle").text("Edit carry-forward rule");
                $("#leaveCarryForwardRuleSave").text("Save changes");
                $("#leaveCarryForwardRuleId").val(data.id);
                $("#leaveCarryForwardRuleName").val(data.name || "");
                $("#leaveCarryForwardRuleCode").val(data.code || "");
                setSelectValue("#leaveCarryForwardRuleLeaveType", data.leaveTypeId);
                $("#leaveCarryForwardRuleMaxDays").val(data.maxCarryForwardDays);
                $("#leaveCarryForwardRuleExpiryMonths").val(data.expiryMonths);
                $("#leaveCarryForwardRuleDescription").val(data.description || "");
                $("#leaveCarryForwardRuleIsActive").prop("checked", data.isActive === true);
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.setFormScope($("#leaveCarryForwardRuleForm"), data);
                }
                App.openModal($("#leaveCarryForwardRuleModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveCarryForwardRuleName").text(data.name || "this carry-forward rule");
            $("#deleteLeaveCarryForwardRuleError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveCarryForwardRuleModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveCarryForwardRuleId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveCarryForwardRuleName").val(),
                Code: $("#leaveCarryForwardRuleCode").val(),
                LeaveTypeId: $("#leaveCarryForwardRuleLeaveType").val(),
                MaxCarryForwardDays: $("#leaveCarryForwardRuleMaxDays").val() || 0,
                ExpiryMonths: $("#leaveCarryForwardRuleExpiryMonths").val() || 0,
                Description: $("#leaveCarryForwardRuleDescription").val(),
                IsActive: $("#leaveCarryForwardRuleIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveCarryForwardRuleSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveCarryForwardRuleModal"));
                    toast("success", response.message || (isEdit ? "Carry-forward rule updated." : "Carry-forward rule created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save carry-forward rules.");
                    } else {
                        toast("error", "Unable to save the carry-forward rule.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveCarryForwardRule").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveCarryForwardRuleError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveCarryForwardRuleModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Carry-forward rule deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveCarryForwardRuleError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete carry-forward rules.");
                    } else {
                        toast("error", "Unable to delete the carry-forward rule.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New rule</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a carry-forward rule",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveCarryForwardRuleGrid", {
            title: "Carry Forward Rules",
            exportFileName: "leave-carry-forward-rules.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load carry-forward rules.");
                    });
            },
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Rule",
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
                { field: "leaveTypeName", headerName: "Leave type", flex: 1, minWidth: 130 },
                {
                    field: "maxCarryForwardDays",
                    headerName: "Max days",
                    flex: 0.75,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
                },
                {
                    field: "expiryMonths",
                    headerName: "Expiry",
                    flex: 0.65,
                    minWidth: 85,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " month(s)";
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
                    nameGetter: function (data) { return data.name || "carry-forward rule"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);