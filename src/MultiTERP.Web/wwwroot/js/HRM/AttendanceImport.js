/* =========================================================
 * HRM Attendance Import
 * Upload Excel attendance data and review import history.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("AttendanceImport.js requires jQuery.");
        return;
    }

    $(function () {
        const gridElement = document.getElementById("AttendanceImportGrid");
        if (!gridElement) {
            return;
        }

        const config = gridElement.dataset;
        const canCreate = config.canCreate === "true";
        const antiForgeryToken = App.token();
        const icons = window.AppIcons;
        const toast = App.toast;
        const ajax = App.ajax;

        const MAX_FILE_BYTES = 10 * 1024 * 1024;
        const ALLOWED_EXTENSION = /\.(xls|xlsx)$/i;

        let grid = null;

        function loadHistory() {
            return ajax({ url: config.historyUrl, method: "GET" })
                .fail(function () {
                    toast("error", "Failed to load import history.");
                });
        }

        const statusLabels = {
            Completed: "Completed",
            PartiallyCompleted: "Partially completed",
            Failed: "Failed"
        };

        const statusTones = {
            Completed: "success",
            PartiallyCompleted: "warning",
            Failed: "danger"
        };

        function statusLabel(value) {
            return statusLabels[value] || value || "-";
        }

        function statusBadge(value) {
            return App.toneBadge(statusLabel(value), statusTones[value] || "muted");
        }

        function resetImportForm() {
            const form = document.getElementById("attendanceImportForm");
            if (form) {
                form.reset();
            }

            $("#attendanceImportError").prop("hidden", true).text("");
            $("#attendanceImportResult")
                .prop("hidden", true)
                .removeClass("alert-success alert-error alert-warning")
                .empty();
        }

        function openImportModal() {
            resetImportForm();
            App.openModal($("#attendanceImportModal"));
        }

        function showUploadError(message) {
            $("#attendanceImportError").text(message).prop("hidden", false);
        }

        function renderUploadResult(response) {
            const $result = $("#attendanceImportResult");
            const imported = Number(response.imported) || 0;
            const updated = Number(response.updated) || 0;
            const skipped = Number(response.skipped) || 0;
            const failed = Number(response.failed) || 0;
            const totalRows = Number(response.totalRows) || 0;
            const ok = response.success === true;
            const hasIssues = skipped > 0 || failed > 0;
            const toneClass = ok
                ? (hasIssues ? "alert-warning" : "alert-success")
                : "alert-error";

            $result
                .removeClass("alert-success alert-error alert-warning")
                .addClass(toneClass)
                .empty()
                .prop("hidden", false);

            $("<p>").text(response.message || (ok ? "Import finished." : "Import failed.")).appendTo($result);

            if (ok || totalRows > 0 || imported + updated + skipped + failed > 0) {
                $("<p>")
                    .addClass("muted")
                    .text(
                        "Total rows: " + totalRows +
                        " · Imported: " + imported +
                        " · Updated: " + updated +
                        " · Skipped: " + skipped +
                        " · Failed: " + failed
                    )
                    .appendTo($result);
            }

            const errors = Array.isArray(response.errors) ? response.errors : [];
            if (errors.length > 0) {
                const $list = $("<ul>").addClass("upload-error-list");
                errors.slice(0, 20).forEach(function (item) {
                    const rowNumber = item && item.rowNumber;
                    const employeeNo = item && item.employeeNo ? " (" + item.employeeNo + ")" : "";
                    const message = item && item.message ? item.message : "Validation error.";
                    const prefix = rowNumber ? "Row " + rowNumber + employeeNo + ": " : "";
                    $("<li>").text(prefix + message).appendTo($list);
                });

                if (errors.length > 20) {
                    $("<li>")
                        .text("... and " + (errors.length - 20) + " more.")
                        .appendTo($list);
                }

                $list.appendTo($result);
            }
        }

        $("#attendanceImportForm").on("submit", function (event) {
            event.preventDefault();
            $("#attendanceImportError").prop("hidden", true).text("");
            $("#attendanceImportResult")
                .prop("hidden", true)
                .removeClass("alert-success alert-error alert-warning")
                .empty();

            const input = document.getElementById("attendanceImportFile");
            if (!input || !input.files || input.files.length === 0) {
                showUploadError("Choose an Excel file to upload.");
                return;
            }

            const file = input.files[0];
            if (!ALLOWED_EXTENSION.test(file.name)) {
                showUploadError("Upload an Excel file with the .xls or .xlsx extension.");
                return;
            }

            if (file.size === 0) {
                showUploadError("The selected file is empty.");
                return;
            }

            if (file.size > MAX_FILE_BYTES) {
                showUploadError("The file is too large. Upload a file smaller than 10 MB.");
                return;
            }

            const formData = new FormData();
            formData.append("file", file);
            formData.append("__RequestVerificationToken", antiForgeryToken);

            const $button = $("#attendanceImportSave").prop("disabled", true);
            $("#attendanceImportSaveText").text("Uploading...");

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
                    const result = response || {};
                    renderUploadResult(result);

                    const imported = Number(result.imported) || 0;
                    const updated = Number(result.updated) || 0;
                    const skipped = Number(result.skipped) || 0;
                    const failed = Number(result.failed) || 0;

                    if ((imported > 0 || updated > 0) && grid) {
                        grid.refresh();
                    }

                    if (result.success === true && failed === 0 && skipped === 0) {
                        toast("success", result.message || "Attendance imported.");
                    } else if (imported > 0 || updated > 0) {
                        toast("warning", result.message || "Attendance imported with some rows skipped.");
                    } else {
                        toast("error", result.message || "No attendance rows were imported.");
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to import attendance.");
                        return;
                    }

                    const response = xhr.responseJSON;
                    showUploadError(
                        response && response.message
                            ? response.message
                            : "Unable to upload the file. Please try again."
                    );
                    toast("error", "Attendance import failed.");
                })
                .always(function () {
                    $button.prop("disabled", false);
                    $("#attendanceImportSaveText").text("Upload");
                });
        });

        const buttons = [];
        if (canCreate) {
            buttons.push({
                html: icons.upload + "<span>Import attendance</span>",
                className: "cg-btn cg-btn-primary",
                title: "Upload an Excel attendance file",
                onClick: openImportModal
            });
        }

        grid = window.initGrid("AttendanceImportGrid", {
            title: "Attendance Import History",
            exportFileName: "attendance-import-history.csv",
            rowData: loadHistory,
            buttons: buttons,
            columnDefs: [
                {
                    field: "fileName",
                    headerName: "File",
                    flex: 1.8,
                    minWidth: 200,
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const fileType = params.data.fileType
                            ? '<div class="muted">' + App.escapeHtml(String(params.data.fileType).toUpperCase()) + "</div>"
                            : "";
                        return "<strong>" + App.escapeHtml(params.data.fileName || "Import file") + "</strong>" + fileType;
                    }
                },
                {
                    field: "importedAt",
                    headerName: "Imported",
                    flex: 1.3,
                    minWidth: 165,
                    valueFormatter: function (params) {
                        return params.value ? App.dateTime(params.value) : "—";
                    }
                },
                {
                    field: "totalRows",
                    headerName: "Rows",
                    flex: 0.6,
                    minWidth: 80,
                    valueFormatter: function (params) {
                        return String(Number(params.value) || 0);
                    }
                },
                {
                    colId: "results",
                    headerName: "Results",
                    flex: 2,
                    minWidth: 280,
                    filter: false,
                    sortable: false,
                    valueGetter: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        return [
                            Number(d.importedRows) || 0,
                            Number(d.updatedRows) || 0,
                            Number(d.skippedRows) || 0,
                            Number(d.failedRows) || 0
                        ].join(" ");
                    },
                    cellRenderer: function (params) {
                        if (!params.data) {
                            return "";
                        }
                        const d = params.data;
                        const imported = Number(d.importedRows) || 0;
                        const updated = Number(d.updatedRows) || 0;
                        const skipped = Number(d.skippedRows) || 0;
                        const failed = Number(d.failedRows) || 0;
                        const parts = [];

                        if (imported > 0) {
                            parts.push(App.toneBadge("Imported " + imported, "success"));
                        }
                        if (updated > 0) {
                            parts.push(App.toneBadge("Updated " + updated, "info"));
                        }
                        if (skipped > 0) {
                            parts.push(App.toneBadge("Skipped " + skipped, "warning"));
                        }
                        if (failed > 0) {
                            parts.push(App.toneBadge("Failed " + failed, "danger"));
                        }

                        return parts.length > 0 ? parts.join(" ") : '<span class="muted">-</span>';
                    }
                },
                {
                    field: "status",
                    headerName: "Status",
                    flex: 1.1,
                    minWidth: 140,
                    cellRenderer: function (params) {
                        return params.data ? statusBadge(params.data.status) : "";
                    }
                },
                {
                    field: "errorSummary",
                    headerName: "Notes",
                    flex: 1.8,
                    minWidth: 190,
                    valueFormatter: function (params) {
                        return params.value ? App.truncate(params.value, 90) : "—";
                    },
                    tooltipValueGetter: function (params) {
                        return params.value || "";
                    }
                }
            ]
        });
    });
})(window.jQuery);
