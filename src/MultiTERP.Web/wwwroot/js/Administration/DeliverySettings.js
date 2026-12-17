/* =========================================================
 * Administration - Delivery Settings
 * SMTP email and WhatsApp Cloud API credentials, tenant scoped.
 * Secrets are write-only: the server only returns presence flags.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("DeliverySettings.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("DeliverySettingsPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canUpdate = config.canUpdate === "true";
        const antiForgeryToken = $('input[name="__RequestVerificationToken"]').first().val();
        const settingsUrl = config.settingsUrl || "";
        const saveUrl = config.saveUrl || "";

        function toast(type, message) {
            if (window.SmartToast && typeof window.SmartToast[type] === "function") {
                window.SmartToast[type](message);
            }
        }

        function setBadge($badge, tone, text) {
            $badge
                .removeClass("badge-muted badge-success badge-warning badge-danger badge-info")
                .addClass("badge-" + tone)
                .text(text);
        }

        function formatDateTime(value) {
            if (!value) {
                return "";
            }

            if (window.CommonGrid && typeof window.CommonGrid.dateTime === "function") {
                return window.CommonGrid.dateTime(value);
            }

            const parsed = new Date(value);
            return isNaN(parsed.getTime()) ? String(value) : parsed.toLocaleString();
        }

        function clearErrors() {
            $("#dsFormError").prop("hidden", true).text("");
            $("#deliverySettingsForm [data-field-error]").text("");
        }

        function showError(message) {
            $("#dsFormError").text(message).prop("hidden", false);
        }

        function showValidationErrors(response) {
            clearErrors();

            if (response && response.message) {
                showError(response.message);
            }

            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    $('#deliverySettingsForm [data-field-error="' + field + '"]').text(text);
                });
            }
        }

        function updateStatus(settings) {
            const emailReady = !!(
                settings.emailEnabled &&
                settings.emailHost &&
                settings.emailFromAddress &&
                (!settings.emailUserName || settings.hasEmailPassword));

            if (emailReady) {
                setBadge($("#dsEmailBadge"), "success", "Connected");
                $("#dsEmailSummary").text(
                    "Sending SMTP mail via " + settings.emailHost + ":" + settings.emailPort +
                    " as " + settings.emailFromAddress + ".");
            } else if (settings.emailEnabled) {
                setBadge($("#dsEmailBadge"), "warning", "Needs setup");
                $("#dsEmailSummary").text("Email delivery is enabled but missing SMTP host, sender address or password.");
            } else {
                setBadge($("#dsEmailBadge"), "muted", "Not configured");
                $("#dsEmailSummary").text("Email delivery is disabled. Sent documents fall back to the local outbox.");
            }

            const whatsAppReady = !!(
                settings.whatsAppEnabled &&
                settings.whatsAppPhoneNumberId &&
                settings.hasWhatsAppAccessToken);

            if (whatsAppReady) {
                setBadge($("#dsWhatsAppBadge"), "success", "Connected");
                $("#dsWhatsAppSummary").text(
                    "Sending through WhatsApp Cloud API " + (settings.whatsAppApiVersion || "v20.0") + ".");
            } else if (settings.whatsAppEnabled) {
                setBadge($("#dsWhatsAppBadge"), "warning", "Needs setup");
                $("#dsWhatsAppSummary").text("WhatsApp delivery is enabled but missing the phone number ID or access token.");
            } else {
                setBadge($("#dsWhatsAppBadge"), "muted", "Not configured");
                $("#dsWhatsAppSummary").text("WhatsApp delivery is disabled. Sends return a wa.me share link instead.");
            }
        }

        function applySettings(settings) {
            settings = settings || {};

            $("#dsEmailEnabled").prop("checked", !!settings.emailEnabled);
            $("#dsEmailHost").val(settings.emailHost || "");
            $("#dsEmailPort").val(settings.emailPort || 587);
            $("#dsEmailUseSsl").prop("checked", settings.emailUseSsl !== false);
            $("#dsEmailUserName").val(settings.emailUserName || "");
            $("#dsEmailFromAddress").val(settings.emailFromAddress || "");
            $("#dsEmailFromName").val(settings.emailFromName || "");
            $("#dsEmailPassword").val("");
            $("#dsEmailPasswordState").text(settings.hasEmailPassword ? "Saved - leave blank to keep" : "Not saved");
            $("#dsClearEmailPassword").prop("checked", false);
            $("#dsClearEmailPasswordRow").prop("hidden", !settings.hasEmailPassword);

            $("#dsWhatsAppEnabled").prop("checked", !!settings.whatsAppEnabled);
            $("#dsWhatsAppPhoneNumberId").val(settings.whatsAppPhoneNumberId || "");
            $("#dsWhatsAppApiVersion").val(settings.whatsAppApiVersion || "v20.0");
            $("#dsWhatsAppAccessToken").val("");
            $("#dsWhatsAppTokenState").text(settings.hasWhatsAppAccessToken ? "Saved - leave blank to keep" : "Not saved");
            $("#dsClearWhatsAppAccessToken").prop("checked", false);
            $("#dsClearWhatsAppAccessTokenRow").prop("hidden", !settings.hasWhatsAppAccessToken);

            $("#dsLastSaved").text(
                settings.lastModifiedAt
                    ? "Last saved " + formatDateTime(settings.lastModifiedAt)
                    : "Not saved yet");

            updateStatus(settings);
        }

        function setReadOnly() {
            if (canUpdate) {
                return;
            }

            $("#deliverySettingsForm")
                .find("input, select, textarea, #dsSaveButton")
                .prop("disabled", true);
        }

        function loadSettings() {
            clearErrors();

            return $.ajax({
                url: settingsUrl,
                method: "GET",
                dataType: "json"
            }).done(function (settings) {
                applySettings(settings);
                setReadOnly();
            }).fail(function (xhr) {
                if (xhr.status === 403 || xhr.status === 401) {
                    toast("error", "You do not have permission to view delivery settings.");
                } else {
                    toast("error", "Unable to load delivery settings.");
                }
            });
        }

        function collectPayload() {
            return {
                EmailEnabled: $("#dsEmailEnabled").is(":checked"),
                EmailHost: $.trim($("#dsEmailHost").val()),
                EmailPort: $("#dsEmailPort").val(),
                EmailUseSsl: $("#dsEmailUseSsl").is(":checked"),
                EmailUserName: $.trim($("#dsEmailUserName").val()),
                EmailPassword: $("#dsEmailPassword").val(),
                ClearEmailPassword: $("#dsClearEmailPassword").is(":checked"),
                EmailFromAddress: $.trim($("#dsEmailFromAddress").val()),
                EmailFromName: $.trim($("#dsEmailFromName").val()),
                WhatsAppEnabled: $("#dsWhatsAppEnabled").is(":checked"),
                WhatsAppPhoneNumberId: $.trim($("#dsWhatsAppPhoneNumberId").val()),
                WhatsAppAccessToken: $("#dsWhatsAppAccessToken").val(),
                ClearWhatsAppAccessToken: $("#dsClearWhatsAppAccessToken").is(":checked"),
                WhatsAppApiVersion: $.trim($("#dsWhatsAppApiVersion").val()),
                __RequestVerificationToken: antiForgeryToken
            };
        }

        $(document).on("click", "[data-secret-toggle]", function () {
            const button = $(this);
            const input = $("#" + button.data("secret-toggle"));

            if (!input.length) {
                return;
            }

            const showing = input.attr("type") === "text";
            input.attr("type", showing ? "password" : "text");
            button.attr("aria-label", showing ? "Show secret" : "Hide secret");
            button.find("i")
                .toggleClass("fa-eye", showing)
                .toggleClass("fa-eye-slash", !showing);
        });

        $("#dsEmailPassword, #dsWhatsAppAccessToken").on("input", function () {
            if ($(this).val()) {
                const clearId = this.id === "dsEmailPassword"
                    ? "#dsClearEmailPassword"
                    : "#dsClearWhatsAppAccessToken";
                $(clearId).prop("checked", false);
            }
        });

        $("#dsReloadButton").on("click", function () {
            loadSettings();
        });

        $("#deliverySettingsForm").on("submit", function (event) {
            event.preventDefault();

            if (!canUpdate) {
                toast("warning", "You do not have permission to change delivery settings.");
                return;
            }

            clearErrors();

            const $button = $("#dsSaveButton");
            $button.prop("disabled", true);

            $.ajax({
                url: saveUrl,
                method: "POST",
                data: collectPayload()
            }).done(function (response) {
                applySettings(response && response.settings ? response.settings : {});
                setReadOnly();
                toast("success", (response && response.message) || "Delivery settings saved.");
            }).fail(function (xhr) {
                if (xhr.status === 400 && xhr.responseJSON) {
                    showValidationErrors(xhr.responseJSON);
                } else if (xhr.status === 403 || xhr.status === 401) {
                    toast("error", "You do not have permission to change delivery settings.");
                } else {
                    toast("error", "Unable to save delivery settings.");
                }
            }).always(function () {
                $button.prop("disabled", !canUpdate);
            });
        });

        loadSettings();
    });
})(window.jQuery);
