/* =========================================================
 * HRM Shift Rotation
 * Single-page CRUD with jQuery AJAX, AG Grid and modals.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("ShiftRotation.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("ShiftRotationGrid");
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
                        toast("error", "Failed to load shift options.");
                    });
            }

            return lookupsPromise;
        }

        function loadData() {
            return ajax({ url: config.listUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load shift rotations.");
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

        function addItemRow(item) {
            const value = item || {};
            const $row = $(
                '<tr class="rotation-item">' +
                '<td><input type="number" class="rotation-item-sequence" min="1" step="1" value="' + (value.sequence || 1) + '" /></td>' +
                '<td><select class="rotation-item-shift"></select></td>' +
                '<td><input type="number" class="rotation-item-days" min="1" step="1" value="' + (value.days || 1) + '" /></td>' +
                '<td><button type="button" class="icon-btn icon-btn-delete rotation-item-remove" title="Remove shift" aria-label="Remove shift">' + icons.trash + "</button></td>" +
                "</tr>");

            const $select = $row.find(".rotation-item-shift");
            App.fillSelect($select, optionItems(lookups.shifts), "Select shift");
            if (value.shiftId) {
                $select.val(value.shiftId);
            }

            $("#rotationItems").append($row);
        }

        function renumberRows() {
            $("#rotationItems tr.rotation-item").each(function (index) {
                $(this).find(".rotation-item-sequence").val(index + 1);
            });
        }

        function setDateValue(selector, value) {
            const $input = $(selector);
            $input.val(value || "");
            $input.trigger("input").trigger("change");
        }

        function resetForm() {
            const form = document.getElementById("shiftRotationForm");
            form.reset();
            $("#shiftRotationId").val("");
            setDateValue("#shiftRotationStartDate", App.localTodayIso());
            $("#shiftRotationIsActive").prop("checked", true);
            $("#rotationItems").empty();
            App.clearFormErrors("#shiftRotationForm");
            $("#shiftRotationItemsError").prop("hidden", true).text("");
            App.clearFormErrors(null, "#shiftRotationItemsError");
        }

        function openCreateModal() {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                addItemRow({ sequence: 1, days: 1 });
                $("#shiftRotationModalTitle").text("New shift rotation");
                $("#shiftRotationSaveText").text("Create rotation");
                App.openModal($("#shiftRotationModal"));
            });
        }

        function openEditModal(data) {
            loadLookups().then(function () {
                if (!lookups) {
                    return;
                }
                resetForm();
                $("#shiftRotationModalTitle").text("Edit shift rotation");
                $("#shiftRotationSaveText").text("Save changes");
                $("#shiftRotationId").val(data.id);
                $("#shiftRotationName").val(data.name || "");
                $("#shiftRotationCode").val(data.code || "");
                setDateValue("#shiftRotationStartDate", App.isoDate(data.startDate));
                $("#shiftRotationDescription").val(data.description || "");
                $("#shiftRotationIsActive").prop("checked", data.isActive === true);

                const items = (data.items || []).slice().sort(function (a, b) {
                    return (a.sequence || 0) - (b.sequence || 0);
                });
                if (items.length === 0) {
                    addItemRow({ sequence: 1, days: 1 });
                } else {
                    items.forEach(function (item) {
                        addItemRow(item);
                    });
                }
                App.openModal($("#shiftRotationModal"));
            });
        }

        function openDeleteModal(data) {
            pendingDelete = data;
            $("#deleteShiftRotationName").text(data.name || "this rotation");
            $("#deleteShiftRotationError").prop("hidden", true).text("");
            App.openModal($("#deleteShiftRotationModal"));
        }

        $("#addRotationItem").on("click", function () {
            const count = $("#rotationItems tr.rotation-item").length;
            addItemRow({ sequence: count + 1, days: 1 });
        });

        $("#rotationItems").on("click", ".rotation-item-remove", function () {
            $(this).closest("tr").remove();
            renumberRows();
        });

        function readItems() {
            const items = [];
            $("#rotationItems tr.rotation-item").each(function () {
                const $row = $(this);
                items.push({
                    ShiftId: $row.find(".rotation-item-shift").val(),
                    Sequence: $row.find(".rotation-item-sequence").val(),
                    Days: $row.find(".rotation-item-days").val()
                });
            });
            return items;
        }

        $("#shiftRotationForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#shiftRotationForm");
            $("#shiftRotationItemsError").prop("hidden", true).text("");

            const id = $("#shiftRotationId").val();
            const isEdit = Boolean(id);
            const payload = {
                Name: $("#shiftRotationName").val(),
                Code: $("#shiftRotationCode").val(),
                StartDate: $("#shiftRotationStartDate").val(),
                Description: $("#shiftRotationDescription").val(),
                IsActive: $("#shiftRotationIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            readItems().forEach(function (item, index) {
                payload["Items[" + index + "].ShiftId"] = item.ShiftId;
                payload["Items[" + index + "].Sequence"] = item.Sequence;
                payload["Items[" + index + "].Days"] = item.Days;
            });

            const $saveButton = $("#shiftRotationSave").prop("disabled", true);
            ajax({
                url: isEdit ? makeUrl(config.updateUrl, id) : config.createUrl,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    App.closeModal($("#shiftRotationModal"));
                    toast("success", response.message || (isEdit ? "Shift rotation updated." : "Shift rotation created."));
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#shiftRotationForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save shift rotations.");
                    } else {
                        toast("error", "Unable to save the shift rotation.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });

        $("#confirmDeleteShiftRotation").on("click", function () {
            if (!pendingDelete) {
                return;
            }

            const $button = $(this).prop("disabled", true);
            $("#deleteShiftRotationError").prop("hidden", true).text("");

            ajax({
                url: makeUrl(config.deleteUrl, pendingDelete.id),
                method: "POST",
                data: { __RequestVerificationToken: antiForgeryToken }
            })
                .done(function (response) {
                    App.closeModal($("#deleteShiftRotationModal"));
                    pendingDelete = null;
                    toast("success", response.message || "Shift rotation deleted.");
                    if (grid) {
                        grid.refresh();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON && xhr.responseJSON.message) {
                        $("#deleteShiftRotationError").text(xhr.responseJSON.message).prop("hidden", false);
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to delete shift rotations.");
                    } else {
                        toast("error", "Unable to delete the shift rotation.");
                    }
                })
                .always(function () {
                    $button.prop("disabled", false);
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.add + "<span>New rotation</span>",
                className: "cg-btn cg-btn-primary",
                title: "Create a shift rotation",
                onClick: openCreateModal
            });
        }

        grid = window.initGrid("ShiftRotationGrid", {
            title: "Shift Rotations",
            exportFileName: "shift-rotations.csv",
            rowData: loadData,
            buttons: buttons,
            columnDefs: [
                {
                    field: "name",
                    headerName: "Rotation",
                    flex: 1.7,
                    minWidth: 190,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        return "<strong>" + App.escapeHtml(params.data.name) + "</strong>";
                    }
                },
                {
                    field: "code",
                    headerName: "Code",
                    flex: 0.8,
                    minWidth: 100
                },
                {
                    field: "startDate",
                    headerName: "Start Date",
                    flex: 1.1,
                    minWidth: 130,
                    valueFormatter: function (params) {
                        return App.formatDate(App.dateOnly(params.value));
                    }
                },
                {
                    field: "cycleDays",
                    headerName: "Cycle",
                    flex: 0.8,
                    minWidth: 100,
                    valueFormatter: function (params) {
                        return (params.value || 0) + " day(s)";
                    }
                },
                {
                    headerName: "Shifts",
                    flex: 2.2,
                    minWidth: 220,
                    colId: "items",
                    valueGetter: function (params) {
                        return (params.data.items || []).map(function (i) {
                            return i.shiftName;
                        }).join(", ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const items = params.data.items || [];
                        if (items.length === 0) {
                            return "-";
                        }
                        return items.map(function (i) {
                            return "<strong>" + App.escapeHtml(i.shiftName) + "</strong>" +
                                ' <span class="muted">(' + (i.days || 0) + "d)</span>";
                        }).join(" &rarr; ");
                    }
                },
                {
                    field: "isActive",
                    headerName: "Status",
                    flex: 0.8,
                    minWidth: 100,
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
                    flex: 0.7,
                    minWidth: 110
                })
            ]
        });
    });
})(window.jQuery);
