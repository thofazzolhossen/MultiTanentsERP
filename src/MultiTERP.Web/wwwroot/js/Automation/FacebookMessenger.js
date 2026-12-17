/* =========================================================
 * Automation - Facebook Messenger
 * Full inbox page + global floating Messenger widget.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("FacebookMessenger.js requires jQuery.");
        return;
    }

    if (window.FacebookMessenger && window.FacebookMessenger.loaded) {
        return;
    }

    const EMOJIS = [
        "😀", "😃", "😄", "😁", "😆", "😅", "😂", "🤣", "😊", "😇",
        "🙂", "😉", "😍", "🥰", "😘", "😗", "😋", "😜", "🤪", "🤗",
        "🤔", "🤨", "😐", "😴", "😢", "😭", "😤", "😡", "🥺", "😎",
        "🤓", "🥳", "😷", "🤝", "👍", "👎", "👌", "🙏", "👏", "💪",
        "❤️", "🧡", "💛", "💚", "💙", "💜", "🖤", "💯", "🔥", "✨",
        "🎉", "🎂", "🎁", "☕", "🍕", "🚀", "✅", "❌", "⭐", "📎"
    ];

    const MAX_FILE_BYTES = 25 * 1024 * 1024;

    window.FacebookMessenger = { loaded: true };

    function esc(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;")
            .replace(/'/g, "&#39;");
    }

    function toast(type, message) {
        if (window.SmartToast && typeof window.SmartToast[type] === "function") {
            window.SmartToast[type](message);
        }
    }

    function parseDate(value) {
        if (!value) return null;
        const date = new Date(value);
        return isNaN(date.getTime()) ? null : date;
    }

    function pad(value) {
        return value < 10 ? "0" + value : String(value);
    }

    function formatTime(value) {
        const date = parseDate(value);
        if (!date) return "";
        let hours = date.getHours();
        const minutes = pad(date.getMinutes());
        const suffix = hours >= 12 ? "PM" : "AM";
        hours = hours % 12 || 12;
        return hours + ":" + minutes + " " + suffix;
    }

    function sameDay(a, b) {
        return a.getFullYear() === b.getFullYear() &&
            a.getMonth() === b.getMonth() &&
            a.getDate() === b.getDate();
    }

    function formatConversationTime(value) {
        const date = parseDate(value);
        if (!date) return "";
        const now = new Date();
        if (sameDay(date, now)) return formatTime(value);

        const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
        if (sameDay(date, yesterday)) return "Yesterday";

        if (date.getFullYear() === now.getFullYear()) {
            return (date.getMonth() + 1) + "/" + date.getDate() + "/" + String(date.getFullYear()).slice(2);
        }

        return date.toLocaleDateString();
    }

    function formatMessageStamp(value) {
        const date = parseDate(value);
        if (!date) return "";
        const now = new Date();
        if (sameDay(date, now)) return formatTime(value);

        const months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
        return months[date.getMonth()] + " " + date.getDate() + ", " + formatTime(value);
    }

    function formatDayDivider(value) {
        const date = parseDate(value);
        if (!date) return "";
        const now = new Date();
        if (sameDay(date, now)) return "Today";

        const yesterday = new Date(now.getFullYear(), now.getMonth(), now.getDate() - 1);
        if (sameDay(date, yesterday)) return "Yesterday";

        const months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
        const label = months[date.getMonth()] + " " + date.getDate();
        return date.getFullYear() === now.getFullYear() ? label : label + ", " + date.getFullYear();
    }

    function formatBytes(bytes) {
        const size = Number(bytes) || 0;
        if (size <= 0) return "";
        if (size < 1024) return size + " B";
        if (size < 1024 * 1024) return (size / 1024).toFixed(1) + " KB";
        return (size / (1024 * 1024)).toFixed(1) + " MB";
    }

    function initials(name) {
        const parts = String(name || "?").trim().split(/\s+/).filter(Boolean);
        if (!parts.length) return "?";
        if (parts.length === 1) return parts[0].slice(0, 1).toUpperCase();
        return (parts[0].slice(0, 1) + parts[1].slice(0, 1)).toUpperCase();
    }

    function avatarHtml(name, pictureUrl, extraClass) {
        const fallback = esc(initials(name));
        const image = pictureUrl
            ? '<img src="' + esc(pictureUrl) + '" alt="" loading="lazy" onerror="this.style.display=\'none\'" />'
            : "";
        return '<span class="fm-avatar ' + (extraClass || "") + '" aria-hidden="true">' +
            '<span class="fm-avatar-fallback">' + fallback + "</span>" + image + "</span>";
    }

    function safeUrl(url) {
        const value = String(url || "").trim();
        return /^https?:\/\//i.test(value) || value.startsWith("/") ? value : "";
    }

    function previewForMessage(message) {
        if (!message) return "Message";
        const text = String(message.text || "").trim().replace(/\s+/g, " ");
        if (text) return text.length > 240 ? text.slice(0, 240) : text;
        const fileName = message.attachmentFileName || "";
        switch (String(message.messageType || "").toLowerCase()) {
            case "image": return "Photo";
            case "video": return "Video";
            case "audio": return "Audio";
            case "file": return fileName ? "Attachment: " + fileName : "Attachment";
            default: return "Message";
        }
    }

    function sortConversations(list) {
        return list.slice().sort(function (a, b) {
            const aTime = parseDate(a.lastMessageAtUtc);
            const bTime = parseDate(b.lastMessageAtUtc);
            return (bTime ? bTime.getTime() : 0) - (aTime ? aTime.getTime() : 0);
        });
    }

    function sortMessages(list) {
        return list.slice().sort(function (a, b) {
            const aTime = parseDate(a.messageAtUtc);
            const bTime = parseDate(b.messageAtUtc);
            return (aTime ? aTime.getTime() : 0) - (bTime ? bTime.getTime() : 0);
        });
    }

    function statusMarkup(message) {
        if (message.direction !== "Outbound") return "";
        const status = String(message.status || "");
        if (status === "Failed") {
            return '<span class="fm-msg-status is-failed" title="Failed to send">' +
                '<i class="fa-solid fa-circle-exclamation" aria-hidden="true"></i> Failed</span>';
        }
        if (status === "Read") {
            return '<span class="fm-msg-status is-read" title="Read">' +
                '<i class="fa-solid fa-check-double" aria-hidden="true"></i></span>';
        }
        if (status === "Delivered") {
            return '<span class="fm-msg-status" title="Delivered">' +
                '<i class="fa-solid fa-check-double" aria-hidden="true"></i></span>';
        }
        return '<span class="fm-msg-status" title="' + esc(status || "Sent") + '">' +
            '<i class="fa-solid fa-check" aria-hidden="true"></i></span>';
    }

    function attachmentMarkup(message) {
        if (!message.hasAttachment) {
            if (message.direction === "Outbound" && message.attachmentFileName) {
                return '<div class="fm-file-card is-unavailable"><i class="fa-solid fa-file" aria-hidden="true"></i>' +
                    "<span><strong>" + esc(message.attachmentFileName) + "</strong><small>Attachment not delivered</small></span></div>";
            }
            return "";
        }
        const url = safeUrl(message.attachmentUrl);
        const fileName = message.attachmentFileName || "Attachment";
        const size = formatBytes(message.attachmentSizeBytes);
        const type = String(message.messageType || "").toLowerCase();

        if (!url) {
            return '<div class="fm-file-card is-unavailable"><i class="fa-solid fa-file" aria-hidden="true"></i>' +
                '<span><strong>' + esc(fileName) + "</strong><small>Attachment unavailable</small></span></div>";
        }

        if (type === "image") {
            return '<a class="fm-msg-media" href="' + esc(url) + '" target="_blank" rel="noopener">' +
                '<img src="' + esc(url) + '" alt="' + esc(fileName) + '" loading="lazy" /></a>';
        }
        if (type === "video") {
            return '<video class="fm-msg-media" src="' + esc(url) + '" controls preload="metadata"></video>';
        }
        if (type === "audio") {
            return '<audio class="fm-msg-audio" src="' + esc(url) + '" controls preload="metadata"></audio>';
        }

        return '<a class="fm-file-card" href="' + esc(url) + '" target="_blank" rel="noopener">' +
            '<i class="fa-solid fa-file-arrow-down" aria-hidden="true"></i>' +
            "<span><strong>" + esc(fileName) + "</strong>" +
            (size ? "<small>" + esc(size) + "</small>" : "") +
            "</span></a>";
    }

    function buildMessageHtml(message) {
        const outbound = message.direction === "Outbound";
        const text = message.text ? esc(message.text).replace(/\r?\n/g, "<br />") : "";
        const attachment = attachmentMarkup(message);
        const failed = String(message.status || "") === "Failed";
        const error = failed && message.errorMessage
            ? '<div class="fm-msg-error">' + esc(message.errorMessage) + "</div>"
            : "";

        const body = (attachment || text)
            ? '<div class="fm-bubble">' + attachment +
              (text ? '<div class="fm-bubble-text">' + text + "</div>" : "") +
              "</div>"
            : "";

        return '<div class="fm-message ' + (outbound ? "is-outbound" : "is-inbound") +
            (failed ? " is-failed" : "") + '" data-message-id="' + esc(message.id) + '">' +
            body +
            '<div class="fm-msg-meta">' +
            '<span class="fm-msg-time" title="' + esc(formatMessageStamp(message.messageAtUtc)) + '">' +
            esc(formatTime(message.messageAtUtc)) + "</span>" +
            statusMarkup(message) +
            "</div>" +
            error +
            "</div>";
    }

    function randomToken() {
        let value = "";
        if (window.crypto && window.crypto.getRandomValues) {
            const bytes = new Uint8Array(16);
            window.crypto.getRandomValues(bytes);
            value = Array.prototype.map.call(bytes, function (b) {
                return ("0" + b.toString(16)).slice(-2);
            }).join("");
        } else {
            value = Math.random().toString(16).slice(2) + Date.now().toString(16);
        }
        return "fm_" + value;
    }

    function copyText(value, successMessage) {
        const text = String(value || "");

        function fallback() {
            const input = document.createElement("textarea");
            input.value = text;
            input.setAttribute("readonly", "");
            input.style.position = "fixed";
            input.style.opacity = "0";
            document.body.appendChild(input);
            input.select();
            try {
                document.execCommand("copy");
                toast("success", successMessage);
            } catch (error) {
                toast("error", "Copy failed. Select the text and copy it manually.");
            } finally {
                document.body.removeChild(input);
            }
        }

        if (navigator.clipboard && window.isSecureContext) {
            navigator.clipboard.writeText(text)
                .then(function () { toast("success", successMessage); })
                .catch(fallback);
            return;
        }
        fallback();
    }

    function initApp($root) {
        if ($root.data("fmInitialized")) {
            return $root.data("fmApp");
        }
        $root.data("fmInitialized", true);

        const el = $root[0];
        const config = el.dataset;
        const isWidget = config.fmWidget === "true";
        const canUpdate = config.fmCanUpdate === "true";
        const searchInput = el.querySelector("[data-fm-search]");
        const filterSelect = el.querySelector("[data-fm-connection-filter]");
        const $conversations = $root.find("[data-fm-conversations]");
        const $empty = $root.find("[data-fm-thread-empty]");
        const $panel = $root.find("[data-fm-thread-panel]");
        const $messages = $root.find("[data-fm-messages]");
        const $input = $root.find("[data-fm-input]");
        const $send = $root.find("[data-fm-send]");
        const $file = $root.find("[data-fm-file]");
        const $uploadChip = $root.find("[data-fm-upload-chip]");
        const $emojiPicker = $root.find("[data-fm-emoji-picker]");
        const $composer = $root.find("[data-fm-composer]");
        const $attachmentBtn = $root.find("[data-fm-attach]");
        const $emojiBtn = $root.find("[data-fm-emoji-toggle]");
        const token = $root.find('input[name="__RequestVerificationToken"]').first().val() ||
            $('input[name="__RequestVerificationToken"]').first().val() || "";

        const pollMs = isWidget ? 8000 : 5000;

        let connections = [];
        let webhookUrl = "";
        let conversations = [];
        let activeConversationId = null;
        let activeConversation = null;
        let messages = [];
        let lastMessageSignature = "";
        let listSignature = "";
        let pendingFile = null;
        let sending = false;
        let uploading = false;
        let polling = false;
        let searchTerm = "";
        let connectionFilter = "";
        let emojiBuilt = false;

        if (!canUpdate) {
            $input.prop("disabled", true).attr("placeholder", "Read-only access");
            $send.prop("disabled", true);
            $attachmentBtn.prop("disabled", true);
            $emojiBtn.prop("disabled", true);
            $root.find("[data-fm-readonly-note]").prop("hidden", false);
        } else {
            $root.find("[data-fm-readonly-note]").prop("hidden", true);
        }

        function hasXhrHeaders() {
            return { "X-Requested-With": "XMLHttpRequest" };
        }

        function visibleConversations() {
            const term = searchTerm.trim().toLowerCase();
            return sortConversations(conversations).filter(function (conv) {
                if (connectionFilter && conv.connectionId !== connectionFilter) return false;
                if (!term) return true;
                const haystack = [
                    conv.participantName,
                    conv.pageName,
                    conv.lastMessagePreview,
                    conv.participantId
                ].join(" ").toLowerCase();
                return haystack.indexOf(term) >= 0;
            });
        }

        function updateSummary(totalUnread) {
            const unread = Math.max(0, Number(totalUnread) || 0);
            if (!isWidget) {
                $("#fmSummaryPages").text(connections.length);
                $("#fmSummaryChats").text(conversations.length);
                $("#fmSummaryUnread").text(unread);
            }
            $(document).trigger("fm:unread", [unread]);
        }

        function renderConversations() {
            const visible = visibleConversations();
            const signature = JSON.stringify(visible.map(function (c) {
                return [c.id, c.unreadCount, c.lastMessagePreview, c.lastMessageAtUtc, c.participantName, c.pageName];
            })) + "|" + activeConversationId;

            if (signature === listSignature) {
                return;
            }
            listSignature = signature;

            if (!conversations.length) {
                $conversations.html(
                    '<div class="fm-list-empty">' +
                    '<i class="fa-regular fa-comment-dots" aria-hidden="true"></i>' +
                    "<strong>No conversations yet</strong>" +
                    "<span>Incoming Messenger chats for your connected pages will appear here.</span>" +
                    "</div>");
                updateSummary(0);
                return;
            }

            if (!visible.length) {
                $conversations.html(
                    '<div class="fm-list-empty">' +
                    '<i class="fa-solid fa-magnifying-glass" aria-hidden="true"></i>' +
                    "<strong>No matching chats</strong>" +
                    "<span>Try another search or choose a different Facebook Page.</span>" +
                    "</div>");
                updateSummary(conversations.reduce(function (sum, c) { return sum + (Number(c.unreadCount) || 0); }, 0));
                return;
            }

            const html = visible.map(function (conv) {
                const unread = Number(conv.unreadCount) || 0;
                const preview = conv.lastMessagePreview || "No messages yet";
                const prefix = conv.lastMessageDirection === "Outbound" && preview !== "No messages yet" ? "You: " : "";
                return '<button type="button" class="fm-conversation' +
                    (conv.id === activeConversationId ? " is-active" : "") +
                    (unread > 0 ? " has-unread" : "") +
                    '" data-fm-conversation-id="' + esc(conv.id) + '">' +
                    avatarHtml(conv.participantName, conv.participantPictureUrl, "fm-avatar--md") +
                    '<span class="fm-conversation-body">' +
                    '<span class="fm-conversation-top">' +
                    '<strong class="fm-conversation-name">' + esc(conv.participantName || "Messenger user") + "</strong>" +
                    '<span class="fm-conversation-time">' + esc(formatConversationTime(conv.lastMessageAtUtc)) + "</span>" +
                    "</span>" +
                    '<span class="fm-conversation-bottom">' +
                    '<span class="fm-conversation-preview">' + (unread > 0 ? '<i class="fa-solid fa-circle fm-unread-dot" aria-hidden="true"></i>' : "") +
                    esc(prefix + preview) + "</span>" +
                    (unread > 0 ? '<span class="fm-unread-badge">' + (unread > 99 ? "99+" : unread) + "</span>" : "") +
                    "</span>" +
                    '<span class="fm-conversation-page">' + esc(conv.pageName || "Facebook Page") + "</span>" +
                    "</span>" +
                    "</button>";
            }).join("");

            $conversations.html(html);
            const totalUnread = conversations.reduce(function (sum, c) { return sum + (Number(c.unreadCount) || 0); }, 0);
            updateSummary(totalUnread);
        }

        function renderConnectionOptions() {
            if (!filterSelect) return;
            const current = connectionFilter;
            let html = '<option value="">All Facebook Pages</option>';
            connections.forEach(function (conn) {
                html += '<option value="' + esc(conn.id) + '">' + esc(conn.pageName || conn.pageId) +
                    (conn.isEnabled ? "" : " (paused)") + "</option>";
            });
            filterSelect.innerHTML = html;
            const stillExists = Array.prototype.some.call(filterSelect.options, function (option) {
                return option.value === current;
            });
            filterSelect.value = stillExists ? current : "";
            if (!stillExists) connectionFilter = "";
        }

        function renderThreadHeader() {
            const conv = activeConversation;
            if (!conv) return;
            $root.find("[data-fm-thread-avatar]").html(
                avatarHtml(conv.participantName, conv.participantPictureUrl, "fm-avatar--sm")
            );
            $root.find("[data-fm-thread-name]").text(conv.participantName || "Messenger user");
            $root.find("[data-fm-thread-page]").text(conv.pageName || "Facebook Page");
            $root.find("[data-fm-full-inbox]").prop("hidden", !isWidget);
        }

        function renderMessages(forceScroll) {
            if (!activeConversationId) {
                $messages.empty();
                return;
            }

            const nearBottom = (function () {
                const node = $messages[0];
                return node.scrollHeight - node.scrollTop - node.clientHeight < 100;
            })();

            if (!messages.length) {
                $messages.html(
                    '<div class="fm-thread-empty-inline">' +
                    '<i class="fa-regular fa-comments" aria-hidden="true"></i>' +
                    "<strong>No messages yet</strong>" +
                    "<span>Send the first message to start the conversation.</span>" +
                    "</div>");
                return;
            }

            let html = "";
            let lastDayKey = "";
            messages.forEach(function (message) {
                const date = parseDate(message.messageAtUtc);
                const dayKey = date ? date.getFullYear() + "-" + date.getMonth() + "-" + date.getDate() : "";
                if (dayKey && dayKey !== lastDayKey) {
                    lastDayKey = dayKey;
                    html += '<div class="fm-day-divider"><span>' + esc(formatDayDivider(message.messageAtUtc)) + "</span></div>";
                }
                html += buildMessageHtml(message);
            });

            $messages.html(html);

            if (forceScroll || nearBottom) {
                $messages.scrollTop($messages[0].scrollHeight);
            }
        }

        function updateConversationFromMessage(message) {
            const conv = conversations.find(function (c) { return c.id === message.conversationId; });
            if (!conv) return;
            conv.lastMessagePreview = previewForMessage(message);
            conv.lastMessageAtUtc = message.messageAtUtc;
            conv.lastMessageDirection = message.direction;
            renderConversations();
        }

        function appendMessage(message) {
            if (!message || !message.id) return;
            const exists = messages.some(function (m) { return m.id === message.id; });
            if (!exists) {
                messages.push(message);
                messages = sortMessages(messages);
            }
            lastMessageSignature = messages.map(function (m) { return m.id + ":" + m.status; }).join("|");
            renderMessages(true);
            updateConversationFromMessage(message);
        }

        function markActiveRead() {
            if (!activeConversationId) return;
            const conv = conversations.find(function (c) { return c.id === activeConversationId; });
            if (conv) {
                if (Number(conv.unreadCount) <= 0) return;
                conv.unreadCount = 0;
                renderConversations();
            }
            $.ajax({
                url: config.fmMarkReadUrl,
                method: "POST",
                data: { __RequestVerificationToken: token, conversationId: activeConversationId },
                dataType: "json",
                headers: hasXhrHeaders()
            });
        }

        function loadMessages(force) {
            if (!activeConversationId) {
                return $.Deferred().resolve().promise();
            }
            const conversationId = activeConversationId;
            return $.ajax({
                url: config.fmMessagesUrl,
                method: "GET",
                data: { conversationId: conversationId, take: 150 },
                dataType: "json",
                headers: hasXhrHeaders()
            }).done(function (response) {
                if (conversationId !== activeConversationId) return;
                const rows = (response && response.messages) || [];
                const signature = rows.map(function (m) { return m.id + ":" + m.status; }).join("|");
                if (!force && signature === lastMessageSignature) {
                    const conv = conversations.find(function (c) { return c.id === conversationId; });
                    if (conv && Number(conv.unreadCount) > 0) {
                        markActiveRead();
                    }
                    return;
                }
                messages = sortMessages(rows);
                lastMessageSignature = signature;
                renderMessages(force);
                if (conversations.some(function (c) { return c.id === conversationId && Number(c.unreadCount) > 0; })) {
                    markActiveRead();
                }
            });
        }

        function selectConversation(conversationId) {
            const conv = conversations.find(function (c) { return c.id === conversationId; });
            if (!conv) return;
            activeConversationId = conversationId;
            activeConversation = conv;
            messages = [];
            lastMessageSignature = "";
            $root.addClass("fm-app--thread-open");
            $empty.prop("hidden", true);
            $panel.prop("hidden", false);
            renderThreadHeader();
            renderConversations();
            renderMessages(true);
            $messages.html(
                '<div class="fm-thread-loading"><i class="fa-solid fa-circle-notch fa-spin" aria-hidden="true"></i></div>');
            loadMessages(true).always(function () {
                markActiveRead();
            });
            if (canUpdate) {
                window.setTimeout(function () { $input.trigger("focus"); }, 30);
            }
        }

        function leaveConversation() {
            activeConversationId = null;
            activeConversation = null;
            messages = [];
            lastMessageSignature = "";
            $root.removeClass("fm-app--thread-open");
            $panel.prop("hidden", true);
            $empty.prop("hidden", false);
            listSignature = "";
            renderConversations();
        }

        function loadConnections() {
            return $.ajax({
                url: config.fmConnectionsUrl,
                method: "GET",
                dataType: "json",
                headers: hasXhrHeaders()
            }).done(function (response) {
                const data = Array.isArray(response) ? { connections: response } : (response || {});
                connections = data.connections || [];
                webhookUrl = data.webhookUrl || "";
                renderConnectionOptions();
                if (!isWidget) {
                    $("#fmSummaryPages").text(connections.length);
                }
                $root.trigger("fm:connections-updated", [data]);
            });
        }

        function loadConversations() {
            const request = $.ajax({
                url: config.fmConversationsUrl,
                method: "GET",
                data: connectionFilter ? { connectionId: connectionFilter } : {},
                dataType: "json",
                headers: hasXhrHeaders()
            }).done(function (response) {
                const data = Array.isArray(response) ? { conversations: response } : (response || {});
                conversations = data.conversations || [];

                if (activeConversationId) {
                    const updated = conversations.find(function (c) { return c.id === activeConversationId; });
                    if (updated) {
                        activeConversation = updated;
                        renderThreadHeader();
                    }
                }

                renderConversations();
            });

            return request;
        }

        function autoSizeInput() {
            const node = $input[0];
            if (!node) return;
            node.style.height = "auto";
            node.style.height = Math.min(node.scrollHeight, 116) + "px";
        }

        function clearPendingFile() {
            pendingFile = null;
            $file.val("");
            $uploadChip.prop("hidden", true);
            $root.find("[data-fm-upload-name]").text("");
        }

        function setFile(file) {
            if (!file) {
                clearPendingFile();
                return;
            }
            if (file.size > MAX_FILE_BYTES) {
                toast("error", "Attachments cannot be larger than 25 MB.");
                clearPendingFile();
                return;
            }
            pendingFile = file;
            $root.find("[data-fm-upload-name]").text(file.name + " · " + formatBytes(file.size));
            $uploadChip.prop("hidden", false);
        }

        function setComposerBusy(busy) {
            $send.prop("disabled", busy || !canUpdate);
            $attachmentBtn.prop("disabled", busy || !canUpdate);
        }

        function sendTextRequest(text) {
            if (!text || !activeConversationId) return $.Deferred().resolve(false).promise();
            sending = true;
            setComposerBusy(true);

            return $.ajax({
                url: config.fmSendTextUrl,
                method: "POST",
                data: {
                    __RequestVerificationToken: token,
                    conversationId: activeConversationId,
                    text: text
                },
                dataType: "json",
                headers: hasXhrHeaders()
            }).done(function (response) {
                if (response && response.data) {
                    appendMessage(response.data);
                }
                if (response && response.success) {
                    $input.val("");
                    autoSizeInput();
                }
            }).fail(function (xhr) {
                const response = (xhr && xhr.responseJSON) || {};
                if (response.data) {
                    appendMessage(response.data);
                }
                toast("error", response.message || "Unable to send the message.");
            }).always(function () {
                sending = false;
                setComposerBusy(false);
            });
        }

        function sendAttachmentRequest(file, text) {
            if (!file || !activeConversationId) return $.Deferred().resolve(false).promise();
            uploading = true;
            setComposerBusy(true);
            let shouldSendText = false;

            const formData = new FormData();
            formData.append("__RequestVerificationToken", token);
            formData.append("conversationId", activeConversationId);
            formData.append("file", file, file.name);

            return $.ajax({
                url: config.fmSendAttachmentUrl,
                method: "POST",
                data: formData,
                processData: false,
                contentType: false,
                dataType: "json",
                headers: hasXhrHeaders()
            }).done(function (response) {
                if (response && response.data) {
                    appendMessage(response.data);
                }
                if (response && response.success) {
                    clearPendingFile();
                    if (text) {
                        shouldSendText = true;
                    }
                }
            }).fail(function (xhr) {
                const response = (xhr && xhr.responseJSON) || {};
                if (response.data) {
                    appendMessage(response.data);
                    clearPendingFile();
                }
                toast("error", response.message || "Unable to send the attachment.");
            }).always(function () {
                uploading = false;
                setComposerBusy(false);
                if (shouldSendText) {
                    sendTextRequest(text);
                }
            });
        }

        function handleSend() {
            if (!canUpdate || sending || uploading || !activeConversationId) return;
            const text = String($input.val() || "").trim();
            if (!pendingFile && !text) return;
            if (pendingFile) {
                sendAttachmentRequest(pendingFile, text);
                return;
            }
            sendTextRequest(text);
        }

        function insertEmoji(emoji) {
            if (!canUpdate) return;
            const node = $input[0];
            if (!node) return;
            const start = typeof node.selectionStart === "number" ? node.selectionStart : node.value.length;
            const end = typeof node.selectionEnd === "number" ? node.selectionEnd : node.value.length;
            node.value = node.value.slice(0, start) + emoji + node.value.slice(end);
            const cursor = start + emoji.length;
            node.selectionStart = node.selectionEnd = cursor;
            $input.trigger("input");
            $input.trigger("focus");
        }

        function buildEmojiPicker() {
            if (emojiBuilt) return;
            emojiBuilt = true;
            $emojiPicker.html(EMOJIS.map(function (emoji) {
                return '<button type="button" class="fm-emoji-btn" data-fm-emoji="' + emoji + '">' + emoji + "</button>";
            }).join(""));
        }

        // --- Events -------------------------------------------------

        $root.on("click", ".fm-conversation", function () {
            selectConversation($(this).attr("data-fm-conversation-id"));
        });

        $root.on("click", "[data-fm-back]", function () {
            leaveConversation();
        });

        if (searchInput) {
            $(searchInput).on("input", function () {
                searchTerm = $(this).val() || "";
                listSignature = "";
                renderConversations();
            });
        }

        if (filterSelect) {
            $(filterSelect).on("change", function () {
                connectionFilter = $(this).val() || "";
                listSignature = "";
                loadConversations();
            });
        }

        $send.on("click", handleSend);

        $input.on("input", autoSizeInput);
        $input.on("keydown", function (event) {
            if (event.key === "Enter" && !event.shiftKey && !event.isComposing) {
                event.preventDefault();
                handleSend();
            }
        });

        $attachmentBtn.on("click", function () {
            if (!canUpdate) return;
            $file.trigger("click");
        });

        $file.on("change", function () {
            const file = this.files && this.files[0] ? this.files[0] : null;
            setFile(file);
        });

        $root.find("[data-fm-upload-clear]").on("click", function () {
            clearPendingFile();
        });

        $emojiBtn.on("click", function (event) {
            event.stopPropagation();
            if (!canUpdate) return;
            buildEmojiPicker();
            $emojiPicker.prop("hidden", !$emojiPicker.prop("hidden"));
        });

        $emojiPicker.on("click", ".fm-emoji-btn", function (event) {
            event.stopPropagation();
            insertEmoji($(this).attr("data-fm-emoji"));
        });

        $(document).on("click", function (event) {
            if ($emojiPicker.prop("hidden")) return;
            if ($(event.target).closest($emojiPicker).length || $(event.target).closest($emojiBtn).length) return;
            $emojiPicker.prop("hidden", true);
        });

        function refreshNow() {
            loadConversations();
            if (activeConversationId) {
                loadMessages(false);
            }
        }

        function poll() {
            if (document.hidden || polling) return;
            polling = true;
            loadConversations().always(function () {
                if (activeConversationId && (document.visibilityState !== "hidden")) {
                    loadMessages(false).always(function () {
                        polling = false;
                    });
                } else {
                    polling = false;
                }
            });
        }

        const api = {
            isWidget: isWidget,
            reloadConnections: loadConnections,
            reloadConversations: loadConversations,
            refreshNow: refreshNow,
            getConnections: function () { return connections; },
            getWebhookUrl: function () { return webhookUrl; },
            openConversation: selectConversation
        };
        $root.data("fmApp", api);

        // Initial load + polling.
        loadConnections();
        loadConversations();
        window.setInterval(poll, pollMs);

        return api;
    }

    function initWidget() {
        const $widget = $("#facebookMessengerWidget");
        if (!$widget.length) return;

        const $panel = $("#fmWidgetPanel");
        const $fab = $("#fmFab");
        const $badge = $("#fmFabBadge");
        let opened = false;

        function setBadge(count) {
            const unread = Math.max(0, Number(count) || 0);
            $badge.text(unread > 99 ? "99+" : String(unread));
            $badge.prop("hidden", unread <= 0);
        }

        function setOpen(open) {
            opened = !!open;
            $panel.prop("hidden", !opened);
            $panel.toggleClass("is-open", opened);
            $widget.toggleClass("is-open", opened);
            $fab.attr("aria-expanded", opened ? "true" : "false");
            $fab.attr("aria-label", opened ? "Close Messenger" : "Open Messenger");
            $panel.attr("aria-hidden", opened ? "false" : "true");

            if (opened) {
                const app = $panel.find("[data-fm-app]").data("fmApp");
                if (app) app.refreshNow();
                window.setTimeout(function () {
                    const $target = $panel.find(".fm-app--thread-open [data-fm-input]:not(:disabled)");
                    if ($target.length) {
                        $target.trigger("focus");
                    } else {
                        $panel.find("[data-fm-search]").trigger("focus");
                    }
                }, 60);
            }
        }

        $fab.on("click", function () {
            setOpen(!opened);
        });

        $panel.on("click", "[data-fm-widget-close]", function () {
            setOpen(false);
            $fab.trigger("focus");
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape" && opened) {
                setOpen(false);
                $fab.trigger("focus");
            }
        });

        $(document).on("fm:unread", function (event, count) {
            setBadge(count);
        });

        $panel.prop("hidden", true);
        $badge.prop("hidden", true);
    }

    function initConnectionsManager() {
        const $modal = $("#fmConnectionsModal");
        const $page = $("#FacebookMessengerPage");
        if (!$modal.length || !$page.length) return;

        const $app = $page.find("[data-fm-app]");
        const token = $app.find('input[name="__RequestVerificationToken"]').first().val() || "";
        const canCreate = $page.data("fm-can-create") === true || $page.attr("data-fm-can-create") === "true";
        const canUpdate = $page.data("fm-can-update") === true || $page.attr("data-fm-can-update") === "true";
        const canDelete = $page.data("fm-can-delete") === true || $page.attr("data-fm-can-delete") === "true";
        const config = $app[0].dataset;
        const $form = $("#fmConnectionForm");
        const $list = $("#fmConnectionsList");
        const $error = $("#fmConnectionError");
        const $save = $("#fmSaveConnection");
        const $cancel = $("#fmResetConnectionForm");
        const $formTitle = $("#fmConnectionFormTitle");
        const $tokenHint = $("#fmConnectionTokenHint");
        const $secretHint = $("#fmConnectionSecretHint");
        let currentConnections = [];
        let editingId = null;
        let webhookUrl = "";
        let lastFocused = null;
        let busy = false;

        function openModal() {
            lastFocused = document.activeElement;
            $modal.prop("hidden", false).addClass("is-open").attr("aria-hidden", "false");
            $("body").addClass("modal-open");
            resetForm();
            const app = $app.data("fmApp");
            if (app) app.reloadConnections();
            window.setTimeout(function () {
                $("#fmConnectionPageId").trigger("focus");
            }, 40);
        }

        function closeModal() {
            $modal.prop("hidden", true).removeClass("is-open").attr("aria-hidden", "true");
            if (!$(".modal.is-open").length) {
                $("body").removeClass("modal-open");
            }
            if (lastFocused && typeof lastFocused.focus === "function") {
                lastFocused.focus();
                lastFocused = null;
            }
        }

        function clearErrors() {
            $error.prop("hidden", true).text("");
            $form.find("[data-fm-field-error]").text("");
        }

        function showErrors(response) {
            clearErrors();
            if (response && response.message) {
                $error.text(response.message).prop("hidden", false);
            }
            if (response && response.errors) {
                Object.keys(response.errors).forEach(function (field) {
                    const messages = response.errors[field];
                    const text = Array.isArray(messages) ? messages.join(" ") : String(messages);
                    $form.find('[data-fm-field-error="' + field + '"]').text(text);
                });
            }
        }

        function resetForm() {
            editingId = null;
            clearErrors();
            $form[0].reset();
            $("#fmConnectionId").val("");
            $("#fmConnectionEnabled").prop("checked", true);
            $formTitle.text("Connect a Facebook Page");
            $tokenHint.prop("hidden", true);
            $secretHint.prop("hidden", true);
            $cancel.prop("hidden", true);
            $("#fmConnectionPageId").prop("readonly", false);
            $("#fmConnectionVerifyToken").val(randomToken());
        }

        function editConnection(connection) {
            editingId = connection.id;
            clearErrors();
            $form[0].reset();
            $("#fmConnectionId").val(connection.id);
            $("#fmConnectionPageId").val(connection.pageId || "");
            $("#fmConnectionPageName").val(connection.pageName || "");
            $("#fmConnectionPageAccessToken").val("");
            $("#fmConnectionAppSecret").val("");
            $("#fmConnectionVerifyToken").val(connection.webhookVerifyToken || "");
            $("#fmConnectionEnabled").prop("checked", connection.isEnabled !== false);
            $formTitle.text("Edit Facebook Page");
            $tokenHint.prop("hidden", !connection.hasPageAccessToken);
            $tokenHint.text(connection.hasPageAccessToken
                ? "A token is already saved. Leave this blank to keep it."
                : "No token saved yet. Paste the page access token.");
            $secretHint.prop("hidden", !connection.hasAppSecret);
            $cancel.prop("hidden", false);
            window.setTimeout(function () {
                $("#fmConnectionPageAccessToken").trigger("focus");
            }, 20);
        }

        function renderConnectionList() {
            if (!currentConnections.length) {
                $list.html(
                    '<div class="fm-list-empty fm-list-empty--compact">' +
                    '<i class="fa-brands fa-facebook" aria-hidden="true"></i>' +
                    "<strong>No Facebook Pages connected</strong>" +
                    "<span>Use the form to connect your first page.</span>" +
                    "</div>");
                return;
            }

            $list.html(currentConnections.map(function (conn) {
                const status = conn.isEnabled
                    ? '<span class="badge badge-success">Active</span>'
                    : '<span class="badge badge-warning">Paused</span>';
                const error = conn.lastError
                    ? '<p class="fm-connection-error"><i class="fa-solid fa-triangle-exclamation" aria-hidden="true"></i> ' + esc(conn.lastError) + "</p>"
                    : "";
                return '<div class="fm-connection-card' + (conn.id === editingId ? " is-editing" : "") + '" data-connection-id="' + esc(conn.id) + '">' +
                    '<div class="fm-connection-main">' +
                    '<div class="fm-connection-title">' +
                    '<span class="fm-connection-page-icon"><i class="fa-brands fa-facebook-f" aria-hidden="true"></i></span>' +
                    '<div><strong>' + esc(conn.pageName || "Facebook Page") + "</strong>" +
                    "<small>Page ID: " + esc(conn.pageId) + "</small></div>" +
                    status +
                    "</div>" +
                    '<div class="fm-connection-meta">' +
                    "<span>Received <strong>" + (Number(conn.totalMessagesReceived) || 0) + "</strong></span>" +
                    "<span>Sent <strong>" + (Number(conn.totalMessagesSent) || 0) + "</strong></span>" +
                    "<span>Last webhook <strong>" + (conn.lastWebhookAtUtc ? esc(formatMessageStamp(conn.lastWebhookAtUtc)) : "—") + "</strong></span>" +
                    "</div>" +
                    error +
                    "</div>" +
                    '<div class="fm-connection-actions">' +
                    (canUpdate
                        ? '<button type="button" class="btn btn-outline btn-sm" data-fm-conn-action="edit" data-id="' + esc(conn.id) + '">' +
                          '<i class="fa-solid fa-pen" aria-hidden="true"></i><span>Edit</span></button>'
                        : "") +
                    (canUpdate
                        ? '<button type="button" class="btn btn-outline btn-sm" data-fm-conn-action="toggle" data-id="' + esc(conn.id) + '" data-enabled="' + (conn.isEnabled ? "false" : "true") + '">' +
                          '<i class="fa-solid ' + (conn.isEnabled ? "fa-pause" : "fa-play") + '" aria-hidden="true"></i>' +
                          "<span>" + (conn.isEnabled ? "Pause" : "Enable") + "</span></button>"
                        : "") +
                    (canDelete
                        ? '<button type="button" class="btn btn-ghost btn-sm fm-danger-btn" data-fm-conn-action="delete" data-id="' + esc(conn.id) + '">' +
                          '<i class="fa-solid fa-trash" aria-hidden="true"></i><span>Delete</span></button>'
                        : "") +
                    "</div>" +
                    "</div>";
            }).join(""));
        }

        function findConnection(id) {
            return currentConnections.find(function (c) { return c.id === id; });
        }

        function postToggle(id, enabled) {
            if (busy) return;
            busy = true;
            $.ajax({
                url: config.fmToggleConnectionUrl,
                method: "POST",
                data: { __RequestVerificationToken: token, id: id, isEnabled: enabled },
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(function (response) {
                toast("success", response.message || "Facebook Page connection updated.");
                const app = $app.data("fmApp");
                if (app) app.reloadConnections();
            }).fail(function (xhr) {
                const response = (xhr && xhr.responseJSON) || {};
                toast("error", response.message || "Unable to update the connection.");
            }).always(function () {
                busy = false;
            });
        }

        function postDelete(id) {
            if (busy) return;
            if (!window.confirm("Disconnect this Facebook Page? Its conversations will be removed from the inbox.")) {
                return;
            }
            busy = true;
            $.ajax({
                url: config.fmDeleteConnectionUrl,
                method: "POST",
                data: { __RequestVerificationToken: token, id: id },
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(function (response) {
                toast("success", response.message || "Facebook Page disconnected.");
                if (editingId === id) resetForm();
                const app = $app.data("fmApp");
                if (app) {
                    app.reloadConnections();
                    app.reloadConversations();
                }
            }).fail(function (xhr) {
                const response = (xhr && xhr.responseJSON) || {};
                toast("error", response.message || "Unable to delete the connection.");
            }).always(function () {
                busy = false;
            });
        }

        // Open modal from anywhere on the page (sidebar gear, summary button, empty state).
        $(document).on("click", "[data-fm-open-connections]", function (event) {
            event.preventDefault();
            openModal();
        });

        $modal.on("click", "[data-fm-modal-close]", function () {
            closeModal();
        });

        $modal.on("click", function (event) {
            if (event.target === $modal[0]) closeModal();
        });

        $(document).on("keydown", function (event) {
            if (event.key === "Escape" && $modal.hasClass("is-open")) {
                closeModal();
            }
        });

        $app.on("fm:connections-updated", function (event, data) {
            currentConnections = (data && data.connections) || [];
            webhookUrl = (data && data.webhookUrl) || webhookUrl;
            if (webhookUrl) {
                $("#fmWebhookUrl").val(webhookUrl);
            }
            renderConnectionList();
        });

        $("#fmNewConnection").on("click", resetForm);

        $cancel.on("click", resetForm);

        $("#fmGenerateVerifyToken").on("click", function () {
            $("#fmConnectionVerifyToken").val(randomToken());
        });

        $("#fmCopyWebhookUrl").on("click", function () {
            const value = $("#fmWebhookUrl").val() || webhookUrl;
            if (!value) {
                toast("warning", "Webhook URL is not available yet.");
                return;
            }
            copyText(value, "Webhook URL copied.");
        });

        $list.on("click", "[data-fm-conn-action]", function () {
            const action = $(this).data("fm-conn-action");
            const id = $(this).attr("data-id");
            const conn = findConnection(id);
            if (!conn) return;

            if (action === "edit") {
                editConnection(conn);
            } else if (action === "toggle") {
                postToggle(id, $(this).attr("data-enabled") === "true");
            } else if (action === "delete") {
                postDelete(id);
            }
        });

        $form.on("submit", function (event) {
            event.preventDefault();
            if (busy) return;
            clearErrors();

            const allowed = editingId ? canUpdate : canCreate;
            if (!allowed) {
                $("#fmFormPermissionError").prop("hidden", false);
                toast("error", "You do not have permission to save Facebook Page connections.");
                return;
            }

            const pageId = $("#fmConnectionPageId").val().trim();
            const pageName = $("#fmConnectionPageName").val().trim();
            const pageToken = $("#fmConnectionPageAccessToken").val().trim();
            const appSecret = $("#fmConnectionAppSecret").val().trim();
            const verifyToken = $("#fmConnectionVerifyToken").val().trim();

            if (!pageId) {
                $form.find('[data-fm-field-error="PageId"]').text("Page ID is required.");
                return;
            }
            if (!pageName) {
                $form.find('[data-fm-field-error="PageName"]').text("Page name is required.");
                return;
            }
            if (!editingId && !pageToken) {
                $form.find('[data-fm-field-error="PageAccessToken"]').text("Page access token is required for a new connection.");
                return;
            }
            if (!verifyToken) {
                $form.find('[data-fm-field-error="WebhookVerifyToken"]').text("Webhook verify token is required.");
                return;
            }

            const payload = {
                __RequestVerificationToken: token,
                Id: editingId || "",
                PageId: pageId,
                PageName: pageName,
                PageAccessToken: pageToken,
                AppSecret: appSecret,
                WebhookVerifyToken: verifyToken,
                IsEnabled: $("#fmConnectionEnabled").is(":checked")
            };

            busy = true;
            $save.prop("disabled", true);

            $.ajax({
                url: config.fmSaveConnectionUrl,
                method: "POST",
                data: payload,
                dataType: "json",
                headers: { "X-Requested-With": "XMLHttpRequest" }
            }).done(function (response) {
                toast("success", response.message || "Facebook Page connection saved.");
                resetForm();
                const app = $app.data("fmApp");
                if (app) {
                    app.reloadConnections();
                    app.reloadConversations();
                }
            }).fail(function (xhr) {
                const response = (xhr && xhr.responseJSON) || {};
                showErrors(response);
                toast("error", response.message || "Unable to save the Facebook Page connection.");
            }).always(function () {
                busy = false;
                $save.prop("disabled", false);
            });
        });
    }

    $(function () {
        $("[data-fm-app]").each(function () {
            initApp($(this));
        });
        initWidget();
        initConnectionsManager();
    });
})(window.jQuery);
