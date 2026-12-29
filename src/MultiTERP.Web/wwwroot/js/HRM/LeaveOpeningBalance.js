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
        const $yearSelect = $filterForm.find('[data-global-filter-field="leaveYear"]');
        const $matrixWrap = $("#leaveOpeningBalanceMatrixWrap");
        const $error = $("#leaveOpeningBalanceMatrixError");
        const $saveButton = $("#leaveOpeningBalanceSaveAll");
        const $discardButton = $("#leaveOpeningBalanceDiscard");
        const $copyButton = $("#leaveOpeningBalanceCopyNext");
        const $copyButtonLabel = $("#leaveOpeningBalanceCopyNextLabel");
        const $changeCount = $("#leaveOpeningBalanceChangeCount");
        const $yearLabel = $("#leaveOpeningBalanceYearLabel");
        const $yearChip = $("#leaveOpeningBalanceYearChip");
        const $yearMeta = $("#leaveOpeningBalanceYearMeta");
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        const state = {
            leaveYear: 0,
            defaultLeaveYear: 0,
            isLeaveYearClosed: false,
            leaveYearName: "",
            columns: [],
            rows: [],
            changes: new Map(),
            saving: false,
            copying: false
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

        function setYearSelect(year) {
            if (!$yearSelect.length || !year) {
                return;
            }
            $yearSelect.val(String(year));
            if (typeof window.syncSelect2 === "function") {
                window.syncSelect2($yearSelect);
            }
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
            const yearText = state.leaveYear ? " for " + state.leaveYear : "";
            $changeCount.text(count === 0
                ? "No changes" + yearText
                : count + " unsaved change" + (count === 1 ? "" : "s") + yearText);

            const busy = state.saving || state.copying;
            const disabled = !canUpdate || busy || count === 0;
            $saveButton.prop("disabled", disabled);
            $discardButton.prop("disabled", busy || count === 0);

            const canCopy = canUpdate &&
                !busy &&
                state.leaveYear > 0 &&
                state.leaveYear < 2100 &&
                state.columns.length > 0 &&
                state.rows.length > 0;
            $copyButton.prop("disabled", !canCopy);
            $copyButtonLabel.text(state.leaveYear > 0
                ? "Copy to " + (state.leaveYear + 1)
                : "Copy to next year");
            $copyButton.attr("title", state.leaveYear > 0
                ? "Copy opening balances from " + state.leaveYear + " to " + (state.leaveYear + 1)
                : "Copy this year's opening balances to the next leave year");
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

            $input.toggleClass("is-dirty", !result.invalid && result.value !== original);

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

        function renderYearInfo(data) {
            const leaveYear = state.leaveYear || "-";
            $yearLabel.text(leaveYear);
            $yearChip.text(leaveYear + (state.isLeaveYearClosed ? " (closed)" : ""));

            const parts = [];
            if (state.leaveYear) {
                parts.push("Editing and saving opening balances for leave year " + state.leaveYear + ".");
                if (state.leaveYearName) {
                    parts.push('Configured as "' + state.leaveYearName + '".');
                }
            }
            if (state.isLeaveYearClosed) {
                parts.push("This leave year is marked closed in Leave Year Selection.");
            }
            if (!canUpdate) {
                parts.push("You have read-only access.");
            }
            $yearMeta.text(parts.length ? parts.join(" ") : "Select a leave year to load opening balances.");
        }

        function renderMatrix(data) {
            state.leaveYear = Number(data.leaveYear) || 0;
            state.defaultLeaveYear = Number(data.defaultLeaveYear) || state.leaveYear;
            state.isLeaveYearClosed = data.isLeaveYearClosed === true;
            state.leaveYearName = data.leaveYearName || "";
            state.columns = data.leaveTypes || [];
            state.rows = data.employees || [];
            state.changes.clear();
            setError("");

            if (state.leaveYear) {
                setYearSelect(state.leaveYear);
            }
            renderYearInfo(data);

            if (!state.columns.length) {
                showEmpty("No leave types are configured yet.");
                updateToolbar();
                return;
            }
            if (!state.rows.length) {
                showEmpty("No employees match the selected filters.");
                updateToolbar();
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
                    const original = Number(cell.openingDays) || 0;
                    const noEntitlement = entitled <= 0;
                    const locked = !canUpdate || (noEntitlement && original <= 0);
                    $input.attr({
                        "max": entitled,
                        "inputmode": "decimal",
                        "aria-label": (row.employeeName || "Employee") + " " +
                            (column.leaveTypeName || "leave type") + " opening days"
                    });
                    $input.data("employee-id", row.employeeId);
                    $input.data("leave-type-id", cell.leaveTypeId);
                    $input.data("entitled", entitled);
                    $input.data("original", original);
                    $input.val(original);
                    $input.prop("disabled", locked);
                    $input.attr("title", noEntitlement
                        ? "No leave policy entitlement is configured for this employee in leave year " + state.leaveYear
                        : "Allowed maximum: " + formatDays(entitled) + " day(s) based on the applicable leave policy");
                    if (!locked && (original > entitled || original < 0)) {
                        $input.addClass("is-invalid");
                    }
                    if (cell.id) {
                        $input.attr("data-record-id", cell.id);
                    }
                    $td.toggleClass("is-no-entitlement", noEntitlement);
                    $td.append($input);
                    const $cap = $('<span class="lob-cell-cap"></span>')
                        .toggleClass("is-empty", noEntitlement)
                        .text(noEntitlement ? "no entitlement" : "max " + formatDays(entitled));
                    $td.append($cap);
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
                    state.columns = [];
                    state.rows = [];
                    state.changes.clear();
                    showEmpty(message);
                    setError(message);
                    updateToolbar();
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
            if (!canUpdate || state.saving || state.copying) {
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

        function copyToNextYear() {
            if (!canUpdate || state.copying || state.saving || !state.leaveYear) {
                return;
            }

            const sourceYear = state.leaveYear;
            const targetYear = sourceYear + 1;
            const query = window.GlobalFilter
                ? window.GlobalFilter.getQuery($filterForm)
                : {};
            const confirmed = window.confirm(
                "Copy opening balances from leave year " + sourceYear + " to " + targetYear +
                " for the selected scope?\n\n" +
                "Existing opening balances in " + targetYear +
                " for the same employees and leave types will be overwritten.");
            if (!confirmed) {
                return;
            }

            state.copying = true;
            updateToolbar();
            setError("");

            ajax({
                url: config.copyUrl,
                method: "POST",
                contentType: "application/json",
                headers: {
                    "X-Requested-With": "XMLHttpRequest",
                    "RequestVerificationToken": antiForgeryToken
                },
                data: JSON.stringify({
                    SourceYear: sourceYear,
                    TargetYear: targetYear,
                    LeaveTypeId: query.leaveTypeId || null,
                    BranchIds: query.branchIds || null,
                    DepartmentIds: query.departmentIds || null,
                    SectionIds: query.sectionIds || null,
                    EmployeeIds: query.employeeIds || null,
                    OverwriteExisting: true
                })
            })
                .done(function (response) {
                    const data = response && response.data;
                    const empty = data && Number(data.sourceCount) === 0;
                    toast(empty ? "info" : "success", (response && response.message) || "Opening balances copied.");
                    if (data && Number(data.copiedCount) > 0) {
                        setYearSelect(targetYear);
                        loadMatrix().always(function () {
                            state.copying = false;
                            updateToolbar();
                        });
                        return;
                    }
                    state.copying = false;
                    updateToolbar();
                })
                .fail(function (xhr) {
                    const message = xhr.responseJSON && xhr.responseJSON.message
                        ? xhr.responseJSON.message
                        : "Unable to copy opening balances to the next leave year.";
                    setError(message);
                    toast("error", message);
                    state.copying = false;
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

        $copyButton.on("click", function () {
            copyToNextYear();
        });

        $filterForm.on("submit", function (event) {
            event.preventDefault();
            loadMatrix();
        });

        $yearSelect.on("change", function () {
            loadMatrix();
        });

        $filterForm.on("globalfilter:reset", function () {
            loadMatrix();
        });

        updateToolbar();
        if (window.GlobalFilter && typeof window.GlobalFilter.loadLookups === "function") {
            window.GlobalFilter.loadLookups($filterForm).then(function (data) {
                if (data && data.currentLeaveYear && !$yearSelect.val()) {
                    setYearSelect(data.currentLeaveYear);
                }
                loadMatrix();
            });
        } else {
            loadMatrix();
        }
    });
})(window.jQuery);
