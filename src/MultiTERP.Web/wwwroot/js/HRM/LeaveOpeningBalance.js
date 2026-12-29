/* =========================================================
 * HRM Leave Opening Balance
 * Employee x leave type editable opening balance matrix.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("LeaveOpeningBalance.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("LeaveOpeningBalanceGrid");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const $filterForm = $("#leaveOpeningBalanceFilterForm");
        const $matrixWrap = $("#leaveOpeningBalanceMatrixWrap");
        const $error = $("#leaveOpeningBalanceMatrixError");
        const $saveButton = $("#leaveOpeningBalanceSaveAll");
        const $discardButton = $("#leaveOpeningBalanceDiscard");
        const $changeCount = $("#leaveOpeningBalanceChangeCount");
        const $yearLabel = $("#leaveOpeningBalanceYearLabel");
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        const state = {
            leaveYear: new Date().getFullYear(),
            columns: [],
            rows: [],
            changes: new Map(),
            saving: false
        };

        function cellKey(employeeId, leaveTypeId) {
            return employeeId + "|" + leaveTypeId;
        }

        function formatDays(value) {
            const number = Number(value);
            if (!isFinite(number)) {
                return "0";
            }
            return App.formatQty ? String(App.formatQty(number)) : String(number);
        }

        function parseDays(raw) {
            const text = String(raw === null || raw === undefined ? "" : raw).trim();
            if (text === "") {
                return 0;
            }
            const value = Number(text);
            return isFinite(value) ? value : NaN;
        }

        function setError(message) {
            if (message) {
                $error.text(message).prop("hidden", false);
            } else {
                $error.text("").prop("hidden", true);
            }
        }

        function updateToolbar() {
            const count = state.changes.size;
            $changeCount.text(count === 0
                ? "No changes"
                : count + " unsaved change" + (count === 1 ? "" : "s"));
            const disabled = !canUpdate || state.saving || count === 0;
            $saveButton.prop("disabled", disabled);
            $discardButton.prop("disabled", state.saving || count === 0);
        }

        function updateCellState($input) {
            const entitled = Number($input.data("entitled")) || 0;
            const value = parseDays($input.val());
            const invalid = !isFinite(value) || value < 0 || value > entitled;
            $input.toggleClass("is-invalid", invalid);
            $input.attr("aria-invalid", invalid ? "true" : "false");
            return { value: value, invalid: invalid, entitled: entitled };
        }

        function refreshChanges($input) {
            const employeeId = $input.data("employee-id");
            const leaveTypeId = $input.data("leave-type-id");
            const original = Number($input.data("original")) || 0;
            const result = updateCellState($input);
            const key = cellKey(employeeId, leaveTypeId);

            if (!result.invalid && result.value !== original) {
                state.changes.set(key, {
                    employeeId: employeeId,
                    leaveTypeId: leaveTypeId,
                    openingDays: result.value
                });
            } else {
                state.changes.delete(key);
            }
            updateToolbar();
        }

        function showEmpty(message) {
            $matrixWrap.empty().append(
                $('<div class="empty-state"></div>').append(
                    $('<p class="muted"></p>').text(message)
                )
            );
        }

        function renderMatrix(data) {
            state.leaveYear = data.leaveYear;
            state.columns = data.leaveTypes || [];
            state.rows = data.employees || [];
            state.changes.clear();
            updateToolbar();
            setError("");

            $yearLabel.text(state.leaveYear);

            if (!state.columns.length) {
                showEmpty("No leave types are configured yet.");
                return;
            }
            if (!state.rows.length) {
                showEmpty("No employees match the selected filters.");
                return;
            }

            const $table = $('<table class="table lob-matrix-table"></table>');
            const $headRow = $('<tr></tr>');
            $('<th class="lob-employee-col"></th>').text("Employee").appendTo($headRow);
            state.columns.forEach(function (column) {
                const $th = $('<th class="lob-type-col"></th>');
                $('<span class="lob-type-name"></span>').text(column.leaveTypeName || "Leave type").appendTo($th);
                if (column.code) {
                    $('<small class="lob-type-code muted"></small>').text(column.code).appendTo($th);
                }
                $th.attr("title", column.leaveTypeName + (column.code ? " (" + column.code + ")" : ""));
                $headRow.append($th);
            });
            $table.append($('<thead></thead>').append($headRow));

            const $body = $('<tbody></tbody>');
            state.rows.forEach(function (row) {
                const $tr = $('<tr></tr>');
                const $employeeCell = $('<td class="lob-employee-col"></td>');
                $('<strong class="lob-employee-name"></strong>').text(row.employeeName || "").appendTo($employeeCell);
                const metaParts = [];
                if (row.employeeNo) {
                    metaParts.push(row.employeeNo);
                }
                if (row.departmentName) {
                    metaParts.push(row.departmentName);
                }
                if (row.branchName) {
                    metaParts.push(row.branchName);
                }
                if (metaParts.length) {
                    $('<div class="muted lob-employee-meta"></div>').text(metaParts.join(" · ")).appendTo($employeeCell);
                }
                $tr.append($employeeCell);

                const cellsById = {};
                (row.cells || []).forEach(function (cell) {
                    cellsById[String(cell.leaveTypeId).toLowerCase()] = cell;
                });
                state.columns.forEach(function (column) {
                    const cell = cellsById[String(column.leaveTypeId).toLowerCase()] || {
                        leaveTypeId: column.leaveTypeId,
                        openingDays: 0,
                        entitledDays: 0,
                        remarks: null
                    };
                    const $td = $('<td class="lob-cell"></td>');
                    const $input = $('<input type="number" class="lob-days-input" min="0" step="0.5" />');
                    const entitled = Number(cell.entitledDays) || 0;
                    $input.attr({
                        "max": entitled,
                        "inputmode": "decimal",
                        "aria-label": (row.employeeName || "Employee") + " " +
                            (column.leaveTypeName || "leave type") + " opening days"
                    });
                    $input.data("employee-id", row.employeeId);
                    $input.data("leave-type-id", cell.leaveTypeId);
                    $input.data("entitled", entitled);
                    $input.data("original", Number(cell.openingDays) || 0);
                    $input.val(Number(cell.openingDays) || 0);
                    $input.prop("disabled", !canUpdate);
                    $input.attr("title",
                        "Allowed maximum: " + formatDays(entitled) + " day(s) based on the applicable leave policy");
                    if (cell.id) {
                        $input.attr("data-record-id", cell.id);
                    }
                    $td.append($input);
                    $td.append(
                        $('<span class="lob-cell-cap"></span>').text("max " + formatDays(entitled))
                    );
                    $tr.append($td);
                });
                $body.append($tr);
            });
            $table.append($body);

            $matrixWrap.empty().append($table);
            updateToolbar();
        }

        function loadMatrix() {
            const query = window.GlobalFilter
                ? window.GlobalFilter.getQuery($filterForm)
                : {};
            state.changes.clear();
            updateToolbar();
            setError("");

            return ajax({
                url: config.matrixUrl,
                method: "GET",
                data: query,
                traditional: true
            })
                .done(function (data) {
                    renderMatrix(data || {});
                })
                .fail(function (xhr) {
                    const message = xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "Failed to load the opening balance matrix.";
                    showEmpty(message);
                    setError(message);
                });
        }

        function validateAllChanges() {
            let firstInvalid = null;
            state.changes.forEach(function (change) {
                const id = cellKey(change.employeeId, change.leaveTypeId);
                const $input = $matrixWrap.find('input.lob-days-input').filter(function () {
                    return cellKey($(this).data("employee-id"), $(this).data("leave-type-id")) === id;
                }).first();
                if (!$input.length) {
                    return;
                }
                const result = updateCellState($input);
                if (result.invalid) {
                    if (!firstInvalid) {
                        firstInvalid = $input;
                    }
                    return;
                }
                change.openingDays = result.value;
            });
            if (firstInvalid) {
                firstInvalid.trigger("focus");
                const employeeCell = firstInvalid.closest("tr").find(".lob-employee-name").text();
                const message = "Opening days for " + employeeCell +
                    " must be between 0 and the applicable leave policy entitlement of " +
                    formatDays(firstInvalid.data("entitled")) + " day(s).";
                setError(message);
                toast("error", message);
                return null;
            }
            return Array.from(state.changes.values());
        }

        function saveChanges() {
            if (!canUpdate || state.saving) {
                return;
            }
            const cells = validateAllChanges();
            if (cells === null) {
                return;
            }
            if (!cells.length) {
                toast("info", "No opening balance changes to save.");
                updateToolbar();
                return;
            }

            state.saving = true;
            updateToolbar();
            setError("");

            ajax({
                url: config.saveUrl,
                method: "POST",
                contentType: "application/json",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "RequestVerificationToken": antiForgeryToken
                },
                data: JSON.stringify({
                    LeaveYear: state.leaveYear,
                    Cells: cells
                })
            })
                .done(function (response) {
                    toast("success", (response && response.message) || "Opening balances saved.");
                    state.saving = false;
                    loadMatrix();
                })
                .fail(function (xhr) {
                    const message = xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "Unable to save opening balance changes.";
                    setError(message);
                    toast("error", message);
                })
                .always(function () {
                    state.saving = false;
                    updateToolbar();
                });
        }

        $matrixWrap.on("input change", "input.lob-days-input", function () {
            refreshChanges($(this));
        });

        $saveButton.on("click", function () {
            saveChanges();
        });

        $discardButton.on("click", function () {
            loadMatrix();
        });

        $filterForm.on("submit", function (event) {
            event.preventDefault();
            loadMatrix();
        });

        $filterForm.on("globalfilter:reset", function () {
            loadMatrix();
        });

        updateToolbar();
        if (window.GlobalFilter && typeof window.GlobalFilter.loadLookups === "function") {
            window.GlobalFilter.loadLookups($filterForm).then(function () {
                loadMatrix();
            });
        } else {
            loadMatrix();
        }
    });
})(window.jQuery);
