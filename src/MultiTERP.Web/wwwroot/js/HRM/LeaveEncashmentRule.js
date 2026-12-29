/* =========================================================
 * HRM Leave Encashment Rule
 * Standalone CRUD page using shared App/grid helpers.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveEncashmentRule.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeaveEncashmentRuleGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const $filterForm = $("#leaveEncashmentRuleFilterForm");
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const makeUrl = App.makeUrl;
        const ajax = App.ajax;
        const formSelector = "#leaveEncashmentRuleForm";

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
            App.fillSelect($("#leaveEncashmentRuleLeaveType"), typeItems(), "Select leave type");
        }

        function setSelectValue(selector, value) {
            $(selector).val(value || "");
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2(selector);
            }
        }

        function resetForm() {
            document.getElementById("leaveEncashmentRuleForm").reset();
            $("#leaveEncashmentRuleId").val("");
            setSelectValue("#leaveEncashmentRuleLeaveType", "");
            $("#leaveEncashmentRuleMaxDays").val("5");
            $("#leaveEncashmentRuleMinBalance").val("0");
            $("#leaveEncashmentRuleIsActive").prop("checked", true);
            App.clearFormErrors(formSelector);
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                fillModalSelects();
                $("#leaveEncashmentRuleModalTitle").text("New encashment rule");
                $("#leaveEncashmentRuleSave").text("Create rule");
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.clearFormScope($("#leaveEncashmentRuleForm"));
                }
                App.openModal($("#leaveEncashmentRuleModal"));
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
                $("#leaveEncashmentRuleModalTitle").text("Edit encashment rule");
                $("#leaveEncashmentRuleSave").text("Save changes");
                $("#leaveEncashmentRuleId").val(data.id);
                $("#leaveEncashmentRuleName").val(data.name || "");
                $("#leaveEncashmentRuleCode").val(data.code || "");
                setSelectValue("#leaveEncashmentRuleLeaveType", data.leaveTypeId);
                $("#leaveEncashmentRuleMaxDays").val(data.maxEncashmentDays);
                $("#leaveEncashmentRuleMinBalance").val(data.minimumBalanceAfterEncashment);
                $("#leaveEncashmentRuleDescription").val(data.description || "");
                $("#leaveEncashmentRuleIsActive").prop("checked", data.isActive === true);
                if (window.HrmOrgScope) {
                    window.HrmOrgScope.setFormScope($("#leaveEncashmentRuleForm"), data);
                }
                App.openModal($("#leaveEncashmentRuleModal"));
            });
        }

        function openDeleteModal(data) {
            if (!data) {
                return;
            }
            pendingDelete = data;
            $("#deleteLeaveEncashmentRuleName").text(data.name || "this encashment rule");
            $("#deleteLeaveEncashmentRuleError").prop("hidden", true).text("");
            App.openModal($("#deleteLeaveEncashmentRuleModal"));
        }

        $(formSelector).on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors(formSelector);

            const id = $("#leaveEncashmentRuleId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leaveEncashmentRuleName").val(),
                Code: $("#leaveEncashmentRuleCode").val(),
                LeaveTypeId: $("#leaveEncashmentRuleLeaveType").val(),
                MaxEncashmentDays: $("#leaveEncashmentRuleMaxDays").val() || 0,
                MinimumBalanceAfterEncashment: $("#leaveEncashmentRuleMinBalance").val() || 0,
                Description: $("#leaveEncashmentRuleDescription").val(),
                IsActive: $("#leaveEncashmentRuleIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $button = $("#leaveEncashmentRuleSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#leaveEncashmentRuleModal"));
                    toast("success", response.message || (isEdit ? "Encashment rule updated." : "Encashment rule created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, formSelector);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save encashment rules.");
                    } else {
                        toast("error", "Unable to save the encashment rule.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("#confirmDeleteLeaveEncashmentRule").on("click", function () {
            if (!pendingDelete) {
                return;
            }
            const target = pendingDelete;
            const $button = $(this).prop("disabled", true);
            $("#deleteLeaveEncashmentRuleError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, target.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteLeaveEncashmentRuleModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Encashment rule deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteLeaveEncashmentRuleError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete encashment rules.");
                    } else {
                        toast("error", "Unable to delete the encashment rule.");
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
                title: "Create an encashment rule",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("LeaveEncashmentRuleGrid", {
            title: "Encashment Rules",
            exportFileName: "leave-encashment-rules.csv",
            rowData: function () {
                return ajax({ url: config.listUrl, method: "GET", data: window.GlobalFilter.getQuery($filterForm), traditional: true })
                    .fail(function () {
                        toast("error", "Failed to load encashment rules.");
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
                    field: "maxEncashmentDays",
                    headerName: "Max days",
                    flex: 0.75,
                    minWidth: 100,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
                },
                {
                    field: "minimumBalanceAfterEncashment",
                    headerName: "Min balance",
                    flex: 0.8,
                    minWidth: 105,
                    valueFormatter: function (params) { return App.formatQty(params.value) + " day(s)"; }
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
                    nameGetter: function (data) { return data.name || "encashment rule"; }
                })
            ]
        });

        window.GlobalFilter.loadLookups($filterForm);
    });
})(window.jQuery);