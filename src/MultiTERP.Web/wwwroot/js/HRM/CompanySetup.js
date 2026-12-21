/* =========================================================
 * HRM Company Setup
 * Single-record tenant profile saved with jQuery AJAX.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("CompanySetup.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("companySetupPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const hasRecord = config.hasRecord === "true";
        const canCreate = config.canCreate === "true";
        const canUpdate = config.canUpdate === "true";
        const editable = hasRecord ? canUpdate : canCreate;
        const form = document.getElementById("companySetupForm");

        if (!form || !editable) {
            return;
        }

        const antiForgeryToken = App.token("#companySetupAntiForgery");
        const toast = App.toast;
        const clearFormErrors = function () {
            App.clearFormErrors("#companySetupForm");
        };

        function value(id) {
            return $("#" + id).val();
        }

        $("#companySetupForm").on("submit", function (event) {
            event.preventDefault();
            clearFormErrors();

            const payload = {
                CompanyName: value("companySetupCompanyName"),
                LegalName: value("companySetupLegalName"),
                CompanyCode: value("companySetupCompanyCode"),
                TaxIdentifier: value("companySetupTaxIdentifier"),
                Email: value("companySetupEmail"),
                Phone: value("companySetupPhone"),
                Website: value("companySetupWebsite"),
                AddressLine1: value("companySetupAddressLine1"),
                AddressLine2: value("companySetupAddressLine2"),
                City: value("companySetupCity"),
                State: value("companySetupState"),
                PostalCode: value("companySetupPostalCode"),
                Country: value("companySetupCountry"),
                CurrencyCode: value("companySetupCurrencyCode"),
                IsActive: $("#companySetupIsActive").is(":checked"),
                __RequestVerificationToken: antiForgeryToken
            };

            const url = hasRecord ? config.updateUrl : config.createUrl;
            const $saveButton = $("#companySetupSave").prop("disabled", true);

            App.ajax({
                url: url,
                method: "POST",
                data: payload
            })
                .done(function (response) {
                    toast("success", response.message || (hasRecord
                        ? "Company setup updated."
                        : "Company setup created."));

                    if (!hasRecord) {
                        window.location.reload();
                    }
                })
                .fail(function (xhr) {
                    if (xhr.status === 400 && xhr.responseJSON) {
                        App.showFormErrors(xhr.responseJSON, "#companySetupForm");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to save company setup.");
                    } else {
                        toast("error", "Unable to save company setup.");
                    }
                })
                .always(function () {
                    $saveButton.prop("disabled", false);
                });
        });
    });
})(window.jQuery);
