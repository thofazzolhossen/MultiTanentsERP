/* =========================================================
 * HRM Bulk Attendance Processing
 * Derive daily attendance records over a date range.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("BulkAttendanceProcessing.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("bulkAttendanceProcessingPage");
        if (!page) {
            return;
        }

        const lookupsUrl = page.dataset.lookupsUrl;
        const processUrl = page.dataset.processUrl ||
            String(lookupsUrl || "").replace(/\/Lookups(\?.*)?$/i, "/Process");
        const canCreate = page.dataset.canCreate === "true";
        const antiForgeryToken = App.token();
        const toast = App.toast;
        const ajax = App.ajax;

        const $submit = $("#bulkAttendanceProcessingSubmit");
        const $submitText = $("#bulkAttendanceProcessingSubmitText");

        let lookups = null;
        let lookupsLoaded = false;
        let submitting = false;

        function updateSubmitState() {
            $submit.prop("disabled", !(canCreate && lookupsLoaded && !submitting));
        }

        function monthStartIso() {
            const now = new Date();
            return now.getFullYear() + "-" + App.pad2(now.getMonth() + 1) + "-01";
        }

        function setDefaultDates() {
            $("#bulkAttendanceProcessingFromDate").val(monthStartIso());
            $("#bulkAttendanceProcessingToDate").val(App.localTodayIso());
        }

        function employeeItems() {
            return ((lookups && lookups.employees) || []).map(function (e) {
                return { id: e.id, name: e.employeeNo + " - " + e.name };
            });
        }

        function setStat(selector, value) {
            $(selector).text(Number(value) || 0);
        }

        function showResult(response) {
            const data = (response && response.data) || {};
            const card = document.getElementById("bulkAttendanceProcessingResultCard");
            const $alert = $("#bulkAttendanceProcessingResult");
            const ok = Boolean(response && response.success !== false);
            const skipped = Number(data.recordsSkipped) || 0;

            if (card) {
                card.hidden = false;
            }

            $alert
                .removeClass("alert-success alert-warning alert-error")
                .addClass(ok ? (skipped > 0 ? "alert-warning" : "alert-success") : "alert-error")
                .prop("hidden", false)
                .text((response && response.message) || data.message || (ok ? "Attendance processed." : "Processing failed."));

            setStat("#bulkAttendanceProcessingEmployees", data.employeesProcessed);
            setStat("#bulkAttendanceProcessingDays", data.daysProcessed);
            setStat("#bulkAttendanceProcessingCreated", data.recordsCreated);
            setStat("#bulkAttendanceProcessingUpdated", data.recordsUpdated);
            setStat("#bulkAttendanceProcessingSkipped", data.recordsSkipped);
        }

        setDefaultDates();

        $("#bulkAttendanceProcessingForm").on("submit", function (event) {
            event.preventDefault();
            App.clearFormErrors("#bulkAttendanceProcessingForm", "#bulkAttendanceProcessingError");

            if (!canCreate || !lookupsLoaded || submitting) {
                return;
            }

            const payload = {
                FromDate: $("#bulkAttendanceProcessingFromDate").val(),
                ToDate: $("#bulkAttendanceProcessingToDate").val(),
                EmployeeId: $("#bulkAttendanceProcessingEmployee").val() || null,
                OverwriteExisting: $("#bulkAttendanceProcessingOverwrite").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            submitting = true;
            updateSubmitState();
            $submitText.text("Processing...");

            ajax({ url: processUrl, method: "POST", data: payload })
                .done(function (response) {
                    showResult(response);
                    const data = (response && response.data) || {};
                    const skipped = Number(data.recordsSkipped) || 0;
                    toast(
                        skipped > 0 ? "warning" : "success",
                        (response && response.message) || data.message || "Attendance processed."
                    );
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(
                            xhr.responseJSON,
                            "#bulkAttendanceProcessingForm",
                            "#bulkAttendanceProcessingError"
                        );
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to process attendance.");
                    } else {
                        toast("error", "Unable to process attendance.");
                    }
                })
                .always(function () {
                    submitting = false;
                    $submitText.text("Process attendance");
                    updateSubmitState();
                });
        });

        updateSubmitState();

        ajax({ url: lookupsUrl, method: "GET" })
            .done(function (data) {
                lookups = data || {};
                lookupsLoaded = true;
                App.fillSelect(
                    $("#bulkAttendanceProcessingEmployee"),
                    employeeItems(),
                    "All active employees"
                );
                if (typeof window.syncSelect2 === "function") {
                    window.syncSelect2("#bulkAttendanceProcessingEmployee");
                }
                updateSubmitState();
            })
            .fail(function () {
                lookupsLoaded = false;
                toast("error", "Failed to load attendance options.");
                updateSubmitState();
            });
    });
})(window.jQuery);
