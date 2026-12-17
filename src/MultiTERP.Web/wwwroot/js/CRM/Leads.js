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
        const canViewDetails = config.canViewDetails === "true";
        const canSendToDeals = config.canSendToDeals === "true";
        const canCreateProposal = config.canCreateProposal === "true";
        const canCreateQuotation = config.canCreateQuotation === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();

/*        const icons = {
            add: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 2.25a.75.75 0 0 1 .75.75v4.25H13a.75.75 0 0 1 0 1.5H8.75V13a.75.75 0 0 1-1.5 0V8.75H3a.75.75 0 0 1 0-1.5h4.25V3A.75.75 0 0 1 8 2.25Z"/></svg>',
            upload: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M8 10.5a.75.75 0 0 1-.75-.75V3.56L5.03 5.78a.75.75 0 0 1-1.06-1.06l3.5-3.5a.75.75 0 0 1 1.06 0l3.5 3.5a.75.75 0 1 1-1.06 1.06L8.75 3.56v6.19a.75.75 0 0 1-.75.75Z"/><path d="M2.5 9.5a.75.75 0 0 1 .75.75v3.25h9.5V10.25a.75.75 0 0 1 1.5 0v3.5a1.25 1.25 0 0 1-1.25 1.25h-10A1.25 1.25 0 0 1 1.75 13.75v-3.5a.75.75 0 0 1 .75-.75Z"/></svg>',
            edit: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M11.7 1.55a1.9 1.9 0 0 1 2.69 2.69l-8.2 8.2a.75.75 0 0 1-.33.19l-3 .8a.75.75 0 0 1-.92-.92l.8-3a.75.75 0 0 1 .19-.33l8.2-8.2Zm1.63 1.06a.4.4 0 0 0-.57 0l-.75.75 1.13 1.13.75-.75a.4.4 0 0 0 0-.57l-.56-.56ZM3.94 9.9l-.4 1.5 1.5-.4 6.38-6.38-1.1-1.1L3.94 9.9Z"/></svg>',
            trash: '<svg viewBox="0 0 16 16" width="14" height="14" fill="currentColor" aria-hidden="true"><path d="M6.5 1.75h3a.75.75 0 0 1 .75.75v.75h2.25a.75.75 0 0 1 0 1.5h-.3l-.63 8.2A1.75 1.75 0 0 1 9.83 14.5H6.17a1.75 1.75 0 0 1-1.74-1.55l-.63-8.2h-.3a.75.75 0 0 1 0-1.5h2.25V2.5a.75.75 0 0 1 .75-.75Zm-1.25 3h5.5l-.61 7.9a.25.25 0 0 1-.25.22H6.17a.25.25 0 0 1-.25-.22l-.67-7.9Z"/></svg>'
        };*/
        const icons = window.AppIcons;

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

        let searchTerm = "";

        function toParam(value) {
            if (value === null || value === undefined) {
                return null;
            }

            if (value instanceof Date) {
                return value.toISOString();
            }

            return String(value);
        }

        // Flatten AG Grid's filter model into the list the server understands.
        function toServerFilters(model) {
            const filters = [];

            Object.keys(model || {}).forEach(function (field) {
                const item = model[field];
                if (!item) {
                    return;
                }

                const conditions = Array.isArray(item.conditions) && item.conditions.length
                    ? item.conditions
                    : [item];

                conditions.forEach(function (condition) {
                    const type = condition.type || "contains";
                    const value = condition.filter !== undefined && condition.filter !== null
                        ? condition.filter
                        : condition.dateFrom;
                    const valueTo = condition.filterTo !== undefined && condition.filterTo !== null
                        ? condition.filterTo
                        : condition.dateTo;
                    const normalized = toParam(value);

                    if (type !== "blank" && type !== "notBlank" &&
                        (normalized === null || normalized === "")) {
                        return;
                    }

                    filters.push({
                        field: field,
                        type: type,
                        value: normalized,
                        valueTo: toParam(valueTo)
                    });
                });
            });

            return filters;
        }

        function listData(params) {
            const sort = Array.isArray(params.sortModel) && params.sortModel.length
                ? params.sortModel[0]
                : null;
            const take = Math.max(params.endRow - params.startRow, 1);

            return ajax({
                url: config.listUrl,
                method: "GET",
                data: {
                    skip: params.startRow,
                    pageSize: take,
                    search: searchTerm || undefined,
                    sortBy: sort ? sort.colId : undefined,
                    sortDir: sort ? sort.sort : undefined,
                    filters: JSON.stringify(toServerFilters(params.filterModel))
                }
            });
        }

        function buildDataSource() {
            return {
                getRows: function (params) {
                    listData(params)
                        .done(function (response) {
                            params.successCallback(response.items || [], Number(response.totalCount) || 0);
                        })
                        .fail(function () {
                            toast("error", "Failed to load leads.");
                            params.failCallback();
                        });
                }
            };
        }

        function currentSort(api) {
            // AG Grid v31+ replaced api.getSortModel() with the column state.
            const columnState = typeof api.getColumnState === "function"
                ? api.getColumnState()
                : [];
            const sorted = columnState.find(function (column) {
                return column.sort;
            });

            return sorted ? { colId: sorted.colId, sort: sorted.sort } : null;
        }

        function exportLeads(api) {
            const sort = currentSort(api);
            const query = {
                search: searchTerm || undefined,
                sortBy: sort ? sort.colId : undefined,
                sortDir: sort ? sort.sort : undefined,
                filters: JSON.stringify(toServerFilters(api.getFilterModel()))
            };

            const encoded = Object.keys(query)
                .filter(function (key) {
                    return query[key] !== undefined && query[key] !== null;
                })
                .map(function (key) {
                    return encodeURIComponent(key) + "=" + encodeURIComponent(query[key]);
                })
                .join("&");

            window.location.href = config.exportUrl + (encoded ? "?" + encoded : "");
        }

        function applySearch(value) {
            searchTerm = value;

            if (!grid) {
                return;
            }

            const api = grid.gridApi;
            const onFirstPage = typeof api.paginationGetCurrentPage !== "function" ||
                api.paginationGetCurrentPage() === 0;

            // Purge without reloading when we can jump to page 1, otherwise the
            // grid would fetch the current block and then fetch it again.
            if (!onFirstPage && typeof api.purgeInfiniteCache === "function") {
                api.purgeInfiniteCache();
                api.paginationGoToFirstPage();
                return;
            }

            if (typeof api.refreshInfiniteCache === "function") {
                api.refreshInfiniteCache();
            }

            if (!onFirstPage) {
                api.paginationGoToFirstPage();
            }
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

        function resetUploadForm() {
            const form = document.getElementById("uploadLeadForm");
            if (form) {
                form.reset();
            }

            $("#leadUploadError").prop("hidden", true).text("");
            $("#leadUploadResult")
                .prop("hidden", true)
                .removeClass("alert-success alert-error alert-warning")
                .empty();
        }

        function openUploadModal() {
            resetUploadForm();
            openModal($("#uploadLeadModal"));
        }

        function showUploadError(message) {
            $("#leadUploadError").text(message).prop("hidden", false);
        }

        function renderUploadResult(response) {
            const $result = $("#leadUploadResult");
            const imported = Number(response.imported) || 0;
            const skipped = Number(response.skipped) || 0;

            $result
                .removeClass("alert-success alert-error alert-warning")
                .addClass(imported > 0 ? (skipped > 0 ? "alert-warning" : "alert-success") : "alert-error")
                .empty()
                .prop("hidden", false);

            $("<p>").text(response.message || "Upload finished.").appendTo($result);

            const errors = Array.isArray(response.errors) ? response.errors : [];
            if (errors.length > 0) {
                const $list = $("<ul>").addClass("upload-error-list");
                errors.slice(0, 20).forEach(function (item) {
                    $("<li>")
                        .text("Row " + item.rowNumber + ": " + item.message)
                        .appendTo($list);
                });

                if (errors.length > 20) {
                    $("<li>")
                        .text("... and " + (errors.length - 20) + " more.")
                        .appendTo($list);
                }

                $list.appendTo($result);
            }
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

        function sendToDeals(data, trigger) {
            const $button = $(trigger);
            if ($button.prop("disabled")) {
                return;
            }

            $button.prop("disabled", true).addClass("is-busy");

            ajax({
                url: makeUrl(config.convertUrl, data.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    toast("success", response.message || "Lead moved to deals.");
                    window.location.href = makeUrl(config.dealsUrl, data.id);
                })
                .fail(function (xhr) {
                    $button.prop("disabled", false).removeClass("is-busy");

                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to move this lead to deals.");
                    } else {
                        toast("error", "Unable to move the lead to deals.");
                    }
                });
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

        $("#uploadLeadForm").on("submit", function (event) {
            event.preventDefault();
            $("#leadUploadError").prop("hidden", true).text("");
            $("#leadUploadResult").prop("hidden", true).empty();

            const input = document.getElementById("leadUploadFile");
            if (!input || !input.files || input.files.length === 0) {
                showUploadError("Choose an Excel file to upload.");
                return;
            }

            const file = input.files[0];
            if (!/\.(xls|xlsx)$/i.test(file.name)) {
                showUploadError("Upload an Excel file with the .xls or .xlsx extension.");
                return;
            }

            const formData = new FormData();
            formData.append("file", file);
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $("#leadUploadSave").prop("disabled", true);
            $("#leadUploadSaveText").text("Uploading...");

            $.ajax({
                url: config.uploadUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false,
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            })
                .done(function (response) {
                    renderUploadResult(response);

                    if (response.imported > 0 && grid) {
                        grid.refresh();
                    }

                    if (response.imported > 0 && (Number(response.skipped) || 0) === 0) {
                        toast("success", response.message || "Leads imported.");
                    } else if (response.imported > 0) {
                        toast("warning", response.message || "Some rows were skipped.");
                    } else {
                        toast("error", response.message || "No leads were imported.");
                    }
                })
                .fail(function (xhr) {
                    const response = xhr.responseJSON;
                    showUploadError(
                        response && response.message
                            ? response.message
                            : "Unable to upload the file. Please try again."
                    );
                    toast("error", "Lead upload failed.");
                })
                .always(function () {
                    $button.prop("disabled", false);
                    $("#leadUploadSaveText").text("Upload");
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
                html: icons.upload + "<span>Upload</span>",
                className: "cg-btn",
                title: "Upload leads from an Excel file",
                onClick: openUploadModal
            });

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
            rowModelType: "infinite",
            dataSource: buildDataSource(),
            cacheBlockSize: 100,
            pageSize: 50,
            pageSizes: [25, 50, 100, 200],
            onSearch: applySearch,
            onExport: exportLeads,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Lead",
                    flex: 1.6,
                    minWidth: 180,
                    filter: "agTextColumnFilter",
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        return "<strong>" + escapeHtml(params.value) + "</strong>" +
                            '<div class="muted">' + escapeHtml(params.data.companyName) + "</div>";
                    }
                },
                {
                    field: "email",
                    headerName: "Contact",
                    flex: 1.8,
                    minWidth: 200,
                    filter: "agTextColumnFilter",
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
                    filter: "agTextColumnFilter",
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.colorBadge(params.value) : "";
                    }
                },
                {
                    field: "leadSourceName",
                    headerName: "Source",
                    flex: 1,
                    minWidth: 120,
                    filter: "agTextColumnFilter",
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.colorBadge(params.value) : "";
                    }
                },
                {
                    field: "estimatedBudget",
                    headerName: "Budget",
                    flex: 1,
                    minWidth: 120,
                    filter: "agNumberColumnFilter",
                    cellRenderer: function (params) {
                        return params.data ? CommonGrid.number(params.value) : "";
                    }
                },
                {
                    field: "nextFollowUpDate",
                    headerName: "Next follow-up",
                    flex: 1.4,
                    minWidth: 190,
                    filter: "agDateColumnFilter",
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
                    filter: "agTextColumnFilter",
                    valueFormatter: function (params) {
                        return params.value || "Unassigned";
                    }
                },
                {
                    field: "isConvertedToDeal",
                    headerName: "Status",
                    flex: 1,
                    minWidth: 120,
                    filter: false,
                    sortable: false,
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
                    flex: 1.1,
                    minWidth: 180,
                    filter: false,
                    sortable: false,
                    resizable: false,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }

                        const wrap = document.createElement("div");
                        wrap.className = "cg-row-actions";

                        if (canViewDetails) {
                            const viewLink = document.createElement("a");
                            viewLink.className = "icon-btn icon-btn-view";
                            viewLink.href = makeUrl(config.detailsUrl, params.data.id);
                            viewLink.title = "View " + params.data.name;
                            viewLink.setAttribute("aria-label", "View " + params.data.name);
                            viewLink.innerHTML = icons.view;
                            wrap.appendChild(viewLink);
                        }

                        if (canSendToDeals) {
                            const isConverted = params.data.isConvertedToDeal === true;
                            const dealButton = document.createElement("button");
                            dealButton.type = "button";
                            dealButton.className = "icon-btn icon-btn-deal";
                            dealButton.disabled = isConverted;
                            dealButton.title = isConverted
                                ? params.data.name + " is already a deal"
                                : "Move " + params.data.name + " to deals";
                            dealButton.setAttribute("aria-label", dealButton.title);
                            dealButton.innerHTML = icons.deal;

                            if (isConverted) {
                                dealButton.classList.add("is-converted");
                            } else {
                                dealButton.addEventListener("click", function () {
                                    sendToDeals(params.data, dealButton);
                                });
                            }

                            wrap.appendChild(dealButton);
                        }

                        if (canCreateProposal) {
                            const proposalLink = document.createElement("a");
                            proposalLink.className = "icon-btn icon-btn-proposal";
                            proposalLink.href = makeUrl(config.proposalUrl, params.data.id);
                            proposalLink.title = "Create proposal for " + params.data.name;
                            proposalLink.setAttribute("aria-label", proposalLink.title);
                            proposalLink.innerHTML = icons.proposal;
                            wrap.appendChild(proposalLink);
                        }

                        if (canCreateQuotation) {
                            const quotationLink = document.createElement("a");
                            quotationLink.className = "icon-btn icon-btn-quotation";
                            quotationLink.href = makeUrl(config.quotationUrl, params.data.id);
                            quotationLink.title = "Create quotation for " + params.data.name;
                            quotationLink.setAttribute("aria-label", quotationLink.title);
                            quotationLink.innerHTML = icons.quotation;
                            wrap.appendChild(quotationLink);
                        }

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

                        if (!canViewDetails && !canSendToDeals && !canCreateProposal &&
                            !canCreateQuotation && !canUpdate && !canDelete) {
                            return '<span class="muted">-</span>';
                        }

                        return wrap;
                    }
                }
            ]
        });
    });
})(window.jQuery);
