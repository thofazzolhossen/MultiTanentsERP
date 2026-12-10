/* =========================================================
 * Leads
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("Leads.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("LeadsGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const canDelete = config.canDelete === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();

        const icons = {
            add: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 2.25a.75.75 0 0 1 .75.75v4.25H13a.75.75 0 0 1 0 1.5H8.75V13a.75.75 0 0 1-1.5 0V8.75H3a.75.75 0 0 1 0-1.5h4.25V3A.75.75 0 0 1 8 2.25Z"/></svg>',
            edit: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M11.7 1.55a1.9 1.9 0 0 1 2.69 2.69l-8.2 8.2a.75.75 0 0 1-.33.19l-3 .8a.75.75 0 0 1-.92-.92l.8-3a.75.75 0 0 1 .19-.33l8.2-8.2Zm1.63 1.06a.4.4 0 0 0-.57 0l-.75.75 1.13 1.13.75-.75a.4.4 0 0 0 0-.57l-.56-.56ZM3.94 9.9l-.4 1.5 1.5-.4 6.38-6.38-1.1-1.1L3.94 9.9Z"/></svg>',
            trash: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M6.5 1.75h3a.75.75 0 0 1 .75.75v.75h2.25a.75.75 0 0 1 0 1.5h-.3l-.63 8.2A1.75 1.75 0 0 1 9.83 14.5H6.17a1.75 1.75 0 0 1-1.74-1.55l-.63-8.2h-.3a.75.75 0 0 1 0-1.5h2.25V2.5a.75.75 0 0 1 .75-.75Zm-1.25 3h5.5l-.61 7.9a.25.25 0 0 1-.25.22H6.17a.25.25 0 0 1-.25-.22l-.67-7.9Z"/></svg>'
        };

        let grid = null;
        let optionsPromise = null;
        let pendingDelete = null;
        let lastFocusedElement = null;

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function makeUrl(template, id) {
            return String(template || "").replace("__id__", encodeURIComponent(id));
        }

        function ajax(options) {
            return $.ajax($.extend({
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }, options));
        }

        function escapeHtml(value) {
            return window.CommonGrid
                ? window.CommonGrid.escapeHtml(value)
                : $("<div>").text(value == null ? "" : value).html();
        }

        function fillSelect($select, items, placeholder) {
            $select.empty();
            $select.append($("<option>").val("").text(placeholder));

            (items || []).forEach(function (item) {
                $select.append($("<option>").val(item.id).text(item.name));
            });
        }

        function loadOptions() {
            if (!optionsPromise) {
                const request = ajax({ url: config.optionsUrl, method: "GET" })
                    .then(function (data) {
                        fillSelect($("#leadCustomerTypeId"), data.customerTypes, "Select customer type");
                        fillSelect($("#leadLeadSourceId"), data.leadSources, "Select lead source");
                        fillSelect($("#leadLeadStageId"), data.leadStages, "Select lead stage");
                        fillSelect($("#leadServiceId"), data.services, "Select service");
                        fillSelect($("#leadAssignedUserId"), data.users, "Unassigned");
                        return data;
                    });

                request.fail(function () {
                    optionsPromise = null;
                    toast("error", "Failed to load lead options.");
                });

                optionsPromise = request;
            }

            return optionsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load leads.");
                });
        }

        function openModal($modal) {
            lastFocusedElement = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");

            window.setTimeout(function () {
                const $field = $modal.find("input:not([type=hidden]), textarea, select").first();
                ($field.length ? $field : $modal.find("button").first()).trigger("focus");
            }, 30);
        }

        function closeModal($modal) {
            $modal.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }

            if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
                lastFocusedElement.focus();
                lastFocusedElement = null;
            }
        }

        function clearFormErrors() {
            $("#leadFormError").prop("hidden", true).text("");
            $("#leadForm [data-field-error]").text("");
        }

        function showFormErrors(response) {
            clearFormErrors();

            if (response && response.message) {
                $("#leadFormError").text(response.message).prop("hidden", false);
            }

            let firstInvalid = null;

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    const $target = $('#leadForm [data-field-error="' + field + '"]');

                    if ($target.length) {
                        $target.text(text);
                        if (!firstInvalid) {
                            firstInvalid = $target.closest(".field").find("input, textarea, select").first();
                        }
                    }
                });
            }

            if (firstInvalid && firstInvalid.length) {
                firstInvalid.trigger("focus");
            }
        }

        function dateInput(value) {
            return value ? String(value).slice(0, 10) : "";
        }

        function resetForm() {
            const form = document.getElementById("leadForm");
            form.reset();
            $("#leadId").val("");
            $("#leadEstimatedBudget").val("0");
            $("#leadIsConvertedToDeal").prop("checked", false);
            clearFormErrors();
        }

        function openCreateModal() {
            loadOptions().done(function () {
                resetForm();
                $("#leadModalTitle").text("New lead");
                $("#leadSaveText").text("Create lead");
                openModal($("#leadModal"));
            });
        }

        function openEditModal(data) {
            loadOptions().done(function () {
                resetForm();
                $("#leadModalTitle").text("Edit lead");
                $("#leadSaveText").text("Save changes");
                $("#leadId").val(data.id);
                $("#leadName").val(data.name || "");
                $("#leadCompanyName").val(data.companyName || "");
                $("#leadEmail").val(data.email || "");
                $("#leadPhone").val(data.phone || "");
                $("#leadEstimatedBudget").val(data.estimatedBudget == null ? "0" : data.estimatedBudget);
                $("#leadCustomerTypeId").val(data.customerTypeId || "");
                $("#leadLeadSourceId").val(data.leadSourceId || "");
                $("#leadLeadStageId").val(data.leadStageId || "");
                $("#leadServiceId").val(data.serviceId || "");
                $("#leadAssignedUserId").val(data.assignedUserId || "");
                $("#leadExpectedCloseDate").val(dateInput(data.expectedCloseDate));
                $("#leadNextFollowUpDate").val(dateInput(data.nextFollowUpDate));
                $("#leadExternalId").val(data.externalId || "");
                $("#leadConvertedToDealTime").val(dateInput(data.convertedToDealTime));
                $("#leadIsConvertedToDeal").prop("checked", data.isConvertedToDeal === true);
                $("#leadRemarks").val(data.remarks || "");
                openModal($("#leadModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteLeadName").text(data.name || "this lead");
            openModal($("#deleteLeadModal"));
        }

        $("#leadForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const id = $("#leadId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#leadName").val(),
                CompanyName: $("#leadCompanyName").val(),
                Email: $("#leadEmail").val(),
                Phone: $("#leadPhone").val(),
                EstimatedBudget: $("#leadEstimatedBudget").val() || "0",
                ExpectedCloseDate: $("#leadExpectedCloseDate").val() || null,
                NextFollowUpDate: $("#leadNextFollowUpDate").val() || null,
                Remarks: $("#leadRemarks").val(),
                CustomerTypeId: $("#leadCustomerTypeId").val(),
                LeadSourceId: $("#leadLeadSourceId").val(),
                LeadStageId: $("#leadLeadStageId").val(),
                ServiceId: $("#leadServiceId").val(),
                AssignedUserId: $("#leadAssignedUserId").val() || null,
                ExternalId: $("#leadExternalId").val(),
                ConvertedToDealTime: $("#leadConvertedToDealTime").val() || null,
                IsConvertedToDeal: $("#leadIsConvertedToDeal").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const $saveButton = $("#leadSave").prop("disabled", true);
            const request = ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            });

            request
                .done(function (response) {
                    closeModal($("#leadModal"));
                    toast("success", response.message || (isEdit ? "Lead updated." : "Lead created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        showFormErrors(xhr.responseJSON);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save leads.");
                    } else {
                        toast("error", "Unable to save the lead.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteLead").on("click", function () {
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
                    closeModal($("#deleteLeadModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Lead deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete leads.");
                    } else {
                        toast("error", "Unable to delete the lead.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        $("[data-modal-close]").on("click", function () {
            closeModal($(this).closest(".modal"));
        });

        $(".modal").on("mousedown", function (event) {
            if (event.target === this) {
                closeModal($(this));
            }
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape") {
                const $open = $(".modal.is-open").last();
                if ($open.length) {
                    closeModal($open);
                }
            }
        });

        const buttons = [];

        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New lead</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a lead",
                onClick: openCreateModal
            });
        }

        loadOptions();

        grid = window.initGrid("LeadsGrid", {
            title: "Leads",
            exportFileName: "leads.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Lead",
                    flex: 1.6,
                    minWidth: 180,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return "<strong>" + escapeHtml(params.value) + "</strong>" +
                            '<div class="muted">' + escapeHtml(params.data.companyName) + "</div>";
                    }
                },
                {
                    headerName: "Contact",
                    flex: 1.8,
                    minWidth: 200,
                    valueGetter: function (params) {
                        return params.data ? params.data.email : "";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return escapeHtml(params.data.email) +
                            '<div class="muted">' + escapeHtml(params.data.phone) + "</div>";
                    }
                },
                {
                    field: "leadStageName",
                    headerName: "Stage",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.colorBadge(params.value) : "";
                    }
                },
                {
                    field: "leadSourceName",
                    headerName: "Source",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.colorBadge(params.value) : "";
                    }
                },
                {
                    field: "estimatedBudget",
                    headerName: "Budget",
                    flex: 1,
                    minWidth: 120,
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.number(params.value) : "";
                    }
                },
                {
                    field: "nextFollowUpDate",
                    headerName: "Next follow-up",
                    flex: 1.4,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (!params.value) {
                            return '<span class="muted">-</span>';
                        }

                        return '<span class="cg-date-with-badge">' +
                            '<span>' + escapeHtml(CommonGrid.date(params.value)) + "</span>" +
                            CommonGrid.relativeDayBadge(params.value, params.data.isConvertedToDeal) +
                            "</span>";
                    }
                },
                {
                    field: "assignedUserName",
                    headerName: "Assigned to",
                    flex: 1.2,
                    minWidth: 150,
                    valueFormatter: function (params) {
                        return params.value || "Unassigned";
                    }
                },
                {
                    field: "isConvertedToDeal",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 120,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        if (params.data.isConvertedToDeal === true) {
                            return "Converted";
                        }

                        const dayDiff = CommonGrid.dayDiffFromToday(params.data.nextFollowUpDate);
                        if (dayDiff === null) {
                            return "Open";
                        }
                        if (dayDiff < 0) {
                            return "Overdue";
                        }
                        if (dayDiff === 0) {
                            return "Due today";
                        }
                        return "Upcoming";
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return CommonGrid.followUpStatusBadge(
                            params.data.nextFollowUpDate,
                            params.data.isConvertedToDeal
                        );
                    }
                },
                {
                    headerName: "Actions",
                    flex: 0.8,
                    minWidth: 120,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (canUpdate) {
                            const editButton = document.createElement("button");
                            editButton.type = "button";
                            editButton.className = "icon-btn icon-btn-edit";
                            editButton.title = "Edit " + params.data.name;
                            editButton.setAttribute("aria-label", "Edit " + params.data.name);
                            editButton.innerHTML = icons.edit;
                            editButton.addEventListener("click", function () {
                                openEditModal(params.data);
                            });
                            wrap.appendChild(editButton);
                        }

                        if (canDelete) {
                            const deleteButton = document.createElement("button");
                            deleteButton.type = "button";
                            deleteButton.className = "icon-btn icon-btn-delete";
                            deleteButton.title = "Delete " + params.data.name;
                            deleteButton.setAttribute("aria-label", "Delete " + params.data.name);
                            deleteButton.innerHTML = icons.trash;
                            deleteButton.addEventListener("click", function () {
                                openDeleteModal(params.data);
                            });
                            wrap.appendChild(deleteButton);
                        }

                        if (!canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
