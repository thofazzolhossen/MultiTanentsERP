using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MultiTERP.Application.Automation;
using MultiTERP.Application.Common.Exceptions;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Domain.Automation.Entities;
using Xunit;

namespace MultiTERP.UnitTests;

public sealed class FacebookMessengerServiceTests
{
    private static readonly DateTime Now = new DateTime(2026, 12, 17, 10, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Connection_save_masks_secrets_preserves_existing_and_rejects_duplicates()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        harness.AddTenant(tenantA, "acme");
        harness.AddTenant(tenantB, "globex");
        harness.AddUser(userA, tenantA, isHost: false);
        harness.AddUser(userB, tenantB, isHost: false);
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantA, "acme");
        var serviceA = CreateService(harness, userA, tenantA, new FakeGraphClient(), new FakeAttachmentStorage());

        var created = await serviceA.SaveConnectionAsync(new AutomationFacebookConnectionRequest
        {
            PageId = "page-100",
            PageName = "Acme Store",
            PageAccessToken = "page-token-secret",
            AppSecret = "app-secret-value",
            WebhookVerifyToken = "verify_token_1",
            IsEnabled = true
        });

        Assert.True(created.HasPageAccessToken);
        Assert.True(created.HasAppSecret);
        Assert.Equal("Acme Store", created.PageName);
        Assert.Equal("verify_token_1", created.WebhookVerifyToken);
        Assert.Single(await serviceA.GetConnectionsAsync());

        var serialized = JsonSerializer.Serialize(created);
        Assert.DoesNotContain("page-token-secret", serialized);
        Assert.DoesNotContain("app-secret-value", serialized);

        // Blank secrets on update keep the stored values.
        var updated = await serviceA.SaveConnectionAsync(new AutomationFacebookConnectionRequest
        {
            Id = created.Id,
            PageId = "page-100",
            PageName = "Acme Flagship",
            PageAccessToken = "   ",
            AppSecret = "",
            WebhookVerifyToken = "verify_token_2",
            IsEnabled = false
        });

        Assert.Equal("Acme Flagship", updated.PageName);
        Assert.Equal("verify_token_2", updated.WebhookVerifyToken);
        Assert.False(updated.IsEnabled);
        Assert.True(updated.HasPageAccessToken);
        Assert.True(updated.HasAppSecret);

        var stored = await harness.Db.AutomationFacebookConnections.SingleAsync();
        Assert.Equal("page-token-secret", stored.PageAccessToken);
        Assert.Equal("app-secret-value", stored.AppSecret);

        // Another tenant cannot see the connection nor reuse the same Facebook Page.
        harness.TenantContext.SetTenant(tenantB, "globex");
        var serviceB = CreateService(harness, userB, tenantB, new FakeGraphClient(), new FakeAttachmentStorage());
        Assert.Empty(await serviceB.GetConnectionsAsync());

        var duplicate = await Assert.ThrowsAsync<ValidationAppException>(() =>
            serviceB.SaveConnectionAsync(new AutomationFacebookConnectionRequest
            {
                PageId = "page-100",
                PageName = "Other Tenant Page",
                PageAccessToken = "other-token",
                WebhookVerifyToken = "verify_other"
            }));
        Assert.Contains("already connected", duplicate.Message);

        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.DeleteConnectionAsync(created.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => serviceB.SetConnectionEnabledAsync(created.Id, true));

        // Host users are not tenant members and cannot use the Messenger inbox APIs.
        var hostId = Guid.NewGuid();
        harness.AddUser(hostId, null, isHost: true);
        await harness.Db.SaveChangesAsync();
        harness.TenantContext.SetHost();
        var hostService = new FacebookMessengerService(
            harness.Db,
            new TestCurrentUser(hostId, null, isHost: true),
            new TestClock(Now),
            new FakeGraphClient(),
            new FakeAttachmentStorage(),
            Options.Create(new FacebookMessengerOptions()));
        await Assert.ThrowsAsync<ForbiddenException>(() => hostService.GetConnectionsAsync());
    }

    [Fact]
    public async Task Send_text_and_attachment_persist_messages_and_serve_attachments_per_tenant()
    {
        await using var harness = new TestHarness();
        var tenantId = Guid.NewGuid();
        var otherTenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var otherUserId = Guid.NewGuid();
        harness.AddTenant(tenantId, "acme");
        harness.AddTenant(otherTenantId, "globex");
        harness.AddUser(userId, tenantId, isHost: false);
        harness.AddUser(otherUserId, otherTenantId, isHost: false);

        var connectionId = Guid.NewGuid();
        var conversationId = Guid.NewGuid();
        harness.Db.AutomationFacebookConnections.Add(new AutomationFacebookConnection
        {
            Id = connectionId,
            TenantId = tenantId,
            PageId = "page-200",
            PageName = "Acme Support",
            PageAccessToken = "token-200",
            WebhookVerifyToken = "verify_200",
            IsEnabled = true
        });
        harness.Db.AutomationFacebookConversations.Add(new AutomationFacebookConversation
        {
            Id = conversationId,
            TenantId = tenantId,
            ConnectionId = connectionId,
            ParticipantId = "psid-1",
            ParticipantName = "Jane Buyer",
            CreationTime = Now
        });
        await harness.Db.SaveChangesAsync();

        harness.TenantContext.SetTenant(tenantId, "acme");
        var graph = new FakeGraphClient
        {
            SendMessageId = "mid-out-1"
        };
        var storage = new FakeAttachmentStorage();
        var service = CreateService(harness, userId, tenantId, graph, storage);

        var sent = await service.SendTextAsync(conversationId, "  Hello there  ");
        Assert.True(sent.Success);
        Assert.Null(sent.Error);
        Assert.NotNull(sent.Message);
        Assert.Equal("Hello there", sent.Message!.Text);
        Assert.Equal(FacebookMessageDirections.Outbound, sent.Message.Direction);
        Assert.Equal("mid-out-1", sent.Message.ExternalMessageId);
        Assert.Equal(FacebookMessageStatus.Sent, sent.Message.Status);
        Assert.Equal("Hello there", graph.LastText);
        Assert.Equal("psid-1", graph.LastRecipientId);
        Assert.Equal("page-200", graph.LastPageId);

        var conversation = await harness.Db.AutomationFacebookConversations.SingleAsync();
        Assert.Equal("Hello there", conversation.LastMessagePreview);
        Assert.Equal(FacebookMessageDirections.Outbound, conversation.LastMessageDirection);
        Assert.Equal(0, conversation.UnreadCount);

        var storedConnection = await harness.Db.AutomationFacebookConnections.SingleAsync();
        Assert.Equal(1, storedConnection.TotalMessagesSent);
        Assert.Equal(Now, storedConnection.LastMessageSentAtUtc);
        Assert.Null(storedConnection.LastError);

        // Attachment send: saved locally and downloadable by the owning tenant only.
        var bytes = Encoding.UTF8.GetBytes("fake-png-bytes");
        await using var upload = new MemoryStream(bytes);
        var attachmentResult = await service.SendAttachmentAsync(
            conversationId,
            upload,
            "../My Photo.PNG",
            "image/png",
            bytes.Length);

        Assert.True(attachmentResult.Success);
        Assert.NotNull(attachmentResult.Message);
        Assert.True(attachmentResult.Message!.HasAttachment);
        Assert.Equal("My Photo.PNG", attachmentResult.Message.AttachmentFileName);
        Assert.Equal("image/png", attachmentResult.Message.AttachmentContentType);
        Assert.Equal(FacebookMessageTypes.Image, attachmentResult.Message.MessageType);
        Assert.Equal(FacebookMessageTypes.Image, graph.LastAttachmentType);
        Assert.Contains(attachmentResult.Message.Id, storage.Saved);

        var opened = await service.OpenAttachmentAsync(attachmentResult.Message.Id);
        Assert.NotNull(opened.Content);
        await using (opened.Content)
        {
            using var reader = new MemoryStream();
            await opened.Content!.CopyToAsync(reader);
            Assert.Equal(bytes, reader.ToArray());
        }
        Assert.Equal("image/png", opened.ContentType);
        Assert.Equal("My Photo.PNG", opened.FileName);

        harness.TenantContext.SetTenant(otherTenantId, "globex");
        var otherService = CreateService(harness, otherUserId, otherTenantId, graph, storage);
        await Assert.ThrowsAsync<NotFoundException>(() =>
            otherService.OpenAttachmentAsync(attachmentResult.Message.Id));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            otherService.GetMessagesAsync(conversationId));
        Assert.Empty(await otherService.GetConversationsAsync(null));

        // Failed sends are recorded with a Failed status and surface the Graph error.
        harness.TenantContext.SetTenant(tenantId, "acme");
        graph.FailWith = "Graph rejected the message.";
        var failed = await service.SendTextAsync(conversationId, "Will fail");
        Assert.False(failed.Success);
        Assert.Equal("Graph rejected the message.", failed.Error);
        Assert.NotNull(failed.Message);
        Assert.Equal(FacebookMessageStatus.Failed, failed.Message!.Status);
        Assert.Equal("Graph rejected the message.", failed.Message.ErrorMessage);

        var failedConnection = await harness.Db.AutomationFacebookConnections.AsNoTracking().SingleAsync();
        Assert.Equal("Graph rejected the message.", failedConnection.LastError);
        Assert.Equal(2, failedConnection.TotalMessagesSent);

        // Validation rejects empty, oversized and disabled-connection sends.
        Assert.False((await service.SendTextAsync(conversationId, "   ")).Success);
        Assert.False((await service.SendTextAsync(conversationId, new string('a', 2001))).Success);
        await using (var empty = new MemoryStream())
        {
            Assert.False((await service.SendAttachmentAsync(
                conversationId, empty, "empty.txt", "text/plain", 0)).Success);
        }

        await service.SetConnectionEnabledAsync(connectionId, false);
        graph.FailWith = null;
        var disabled = await service.SendTextAsync(conversationId, "Blocked while disabled");
        Assert.False(disabled.Success);
        Assert.Null(disabled.Message);
        Assert.Contains("disabled", disabled.Error, StringComparison.OrdinalIgnoreCase);

        var messages = await service.GetMessagesAsync(conversationId);
        Assert.Equal(3, messages.Count);
        Assert.Contains(messages, m => m.Text == "Hello there" && m.Status == FacebookMessageStatus.Sent);
        Assert.Contains(messages, m => m.MessageType == FacebookMessageTypes.Image && m.HasAttachment);
        Assert.Contains(messages, m => m.Text == "Will fail" && m.Status == FacebookMessageStatus.Failed);
    }

    [Fact]
    public async Task Webhook_verification_signature_ingest_and_receipts_work_across_tenants()
    {
        await using var harness = new TestHarness();
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();
        harness.AddTenant(tenantA, "acme");
        harness.AddTenant(tenantB, "globex");
        harness.AddUser(userA, tenantA, isHost: false);
        harness.AddUser(userB, tenantB, isHost: false);

        var sharedSecret = "meta-app-secret";
        var connectionA = new AutomationFacebookConnection
        {
            TenantId = tenantA,
            PageId = "page-a",
            PageName = "Acme Page",
            PageAccessToken = "token-a",
            AppSecret = sharedSecret,
            WebhookVerifyToken = "verify_page_a",
            IsEnabled = true,
            CreatorId = userA
        };
        var connectionB = new AutomationFacebookConnection
        {
            TenantId = tenantB,
            PageId = "page-b",
            PageName = "Globex Page",
            PageAccessToken = "token-b",
            AppSecret = sharedSecret,
            WebhookVerifyToken = "verify_page_b",
            IsEnabled = true,
            CreatorId = userB
        };
        harness.Db.AutomationFacebookConnections.AddRange(connectionA, connectionB);

        // Pre-existing outbound message so a read receipt can update its status.
        var outboundConversation = new AutomationFacebookConversation
        {
            TenantId = tenantA,
            ConnectionId = connectionA.Id,
            ParticipantId = "psid-read",
            ParticipantName = "Read Tester"
        };
        harness.Db.AutomationFacebookConversations.Add(outboundConversation);
        harness.Db.AutomationFacebookMessages.Add(new AutomationFacebookMessage
        {
            TenantId = tenantA,
            ConversationId = outboundConversation.Id,
            ConnectionId = connectionA.Id,
            Direction = FacebookMessageDirections.Outbound,
            MessageType = FacebookMessageTypes.Text,
            Text = "Sent earlier",
            ExternalMessageId = "mid-out-existing",
            SenderId = "page-a",
            Status = FacebookMessageStatus.Sent,
            MessageAtUtc = Now.AddMinutes(-5)
        });
        await harness.Db.SaveChangesAsync();

        var graph = new FakeGraphClient
        {
            UserProfile = new FacebookUserProfile("Jane Messenger", "https://cdn.example/jane.jpg")
        };
        var storage = new FakeAttachmentStorage();
        var ingest = new FacebookMessengerIngestService(
            harness.Db,
            new TestClock(Now),
            graph,
            storage,
            Options.Create(new FacebookMessengerOptions()));

        Assert.True(await ingest.VerifyWebhookAsync("subscribe", "verify_page_a"));
        Assert.True(await ingest.VerifyWebhookAsync("subscribe", "verify_page_b"));
        Assert.False(await ingest.VerifyWebhookAsync("subscribe", "wrong-token"));
        Assert.False(await ingest.VerifyWebhookAsync("unsubscribe", "verify_page_a"));
        Assert.False(await ingest.VerifyWebhookAsync("subscribe", ""));

        // HMAC helper validates against the raw body.
        var body = JsonSerializer.Serialize(new
        {
            @object = "page",
            entry = new object[]
            {
                new
                {
                    id = "page-a",
                    time = 1765965600000,
                    messaging = new object[]
                    {
                        new
                        {
                            sender = new { id = "psid-1" },
                            recipient = new { id = "page-a" },
                            timestamp = 1765965600000,
                            message = new
                            {
                                mid = "mid-in-1",
                                text = "Hello from Messenger"
                            }
                        },
                        new
                        {
                            sender = new { id = "psid-1" },
                            recipient = new { id = "page-a" },
                            timestamp = 1765965600000,
                            message = new
                            {
                                mid = "mid-in-1",
                                text = "Hello from Messenger"
                            }
                        }
                    }
                },
                new
                {
                    id = "page-b",
                    time = 1765965600000,
                    messaging = new object[]
                    {
                        new
                        {
                            sender = new { id = "psid-2" },
                            recipient = new { id = "page-b" },
                            timestamp = 1765965601000,
                            message = new
                            {
                                mid = "mid-in-2",
                                text = "Globex inquiry"
                            }
                        }
                    }
                }
            }
        });

        // Invalid or missing signatures are rejected when an app secret is configured.
        var rejected = await ingest.IngestAsync(body, Sign(sharedSecret, body + "tampered"));
        Assert.True(rejected.SignatureRejected);
        Assert.Equal(0, rejected.MessagesStored);
        Assert.Equal(0, await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters().CountAsync(m => m.Text != "Sent earlier"));

        var result = await ingest.IngestAsync(body, Sign(sharedSecret, body));
        Assert.False(result.SignatureRejected);
        Assert.Equal(2, result.PagesMatched);
        Assert.Equal(2, result.MessagesStored);
        Assert.Equal(1, result.MessagesSkipped);

        // Redelivery of the same payload is fully deduplicated.
        var duplicate = await ingest.IngestAsync(body, Sign(sharedSecret, body));
        Assert.Equal(0, duplicate.MessagesStored);
        Assert.True(duplicate.MessagesSkipped >= 2);

        var inboundMessages = await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters()
            .Where(m => m.Direction == FacebookMessageDirections.Inbound)
            .ToListAsync();
        Assert.Equal(2, inboundMessages.Count);
        Assert.Contains(inboundMessages, m => m.ExternalMessageId == "mid-in-1");
        Assert.Contains(inboundMessages, m => m.ExternalMessageId == "mid-in-2");

        var inboundA = await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters()
            .SingleAsync(m => m.ExternalMessageId == "mid-in-1");
        Assert.Equal(tenantA, inboundA.TenantId);
        Assert.Equal("Hello from Messenger", inboundA.Text);
        Assert.Equal(FacebookMessageStatus.Received, inboundA.Status);
        Assert.Equal("psid-1", inboundA.SenderId);

        var conversationA = await harness.Db.AutomationFacebookConversations.IgnoreQueryFilters()
            .SingleAsync(c => c.ParticipantId == "psid-1");
        Assert.Equal(tenantA, conversationA.TenantId);
        Assert.Equal("Jane Messenger", conversationA.ParticipantName);
        Assert.Equal("https://cdn.example/jane.jpg", conversationA.ParticipantPictureUrl);
        Assert.Equal("Hello from Messenger", conversationA.LastMessagePreview);
        Assert.Equal(1, conversationA.UnreadCount);

        var inboundB = await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters()
            .SingleAsync(m => m.ExternalMessageId == "mid-in-2");
        Assert.Equal(tenantB, inboundB.TenantId);
        Assert.Equal(connectionB.Id, inboundB.ConnectionId);
        Assert.Equal("Globex inquiry", inboundB.Text);

        // Tenant isolation: each tenant sees only its own conversation and messages.
        harness.TenantContext.SetTenant(tenantA, "acme");
        var serviceA = CreateService(harness, userA, tenantA, graph, storage);
        var conversationsA = await serviceA.GetConversationsAsync(null);
        Assert.Equal(2, conversationsA.Count);
        Assert.DoesNotContain(conversationsA, c => c.ParticipantId == "psid-2");
        var inboundList = await serviceA.GetMessagesAsync(conversationA.Id);
        Assert.Single(inboundList);
        Assert.Equal("Hello from Messenger", inboundList[0].Text);

        harness.TenantContext.SetTenant(tenantB, "globex");
        var serviceB = CreateService(harness, userB, tenantB, graph, storage);
        var conversationsB = await serviceB.GetConversationsAsync(null);
        Assert.Single(conversationsB);
        Assert.Equal("psid-2", conversationsB[0].ParticipantId);

        var storedConnections = await harness.Db.AutomationFacebookConnections.IgnoreQueryFilters().ToListAsync();
        Assert.Equal(1, storedConnections.Single(c => c.PageId == "page-a").TotalMessagesReceived);
        Assert.Equal(1, storedConnections.Single(c => c.PageId == "page-b").TotalMessagesReceived);
        Assert.Equal(Now, storedConnections.Single(c => c.PageId == "page-a").LastWebhookAtUtc);

        // Attachment ingest downloads and stores the media locally.
        var attachmentBody = JsonSerializer.Serialize(new
        {
            @object = "page",
            entry = new object[]
            {
                new
                {
                    id = "page-a",
                    time = 1765965660000,
                    messaging = new object[]
                    {
                        new
                        {
                            sender = new { id = "psid-1" },
                            recipient = new { id = "page-a" },
                            timestamp = 1765965660000,
                            message = new
                            {
                                mid = "mid-in-attachment",
                                attachments = new object[]
                                {
                                    new
                                    {
                                        type = "image",
                                        payload = new
                                        {
                                            url = "https://cdn.example/photo.jpg",
                                            title = "photo.jpg"
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        });

        graph.Download = new FacebookGraphAttachmentDownload(
            new MemoryStream(Encoding.UTF8.GetBytes("jpeg-data")),
            "image/jpeg",
            9);

        var attachmentResult = await ingest.IngestAsync(attachmentBody, Sign(sharedSecret, attachmentBody));
        Assert.Equal(1, attachmentResult.MessagesStored);
        var attachmentMessage = await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters()
            .SingleAsync(m => m.ExternalMessageId == "mid-in-attachment");
        Assert.Equal(FacebookMessageTypes.Image, attachmentMessage.MessageType);
        Assert.False(string.IsNullOrWhiteSpace(attachmentMessage.AttachmentStoragePath));
        Assert.Equal("photo.jpg", attachmentMessage.AttachmentFileName);
        Assert.Equal("image/jpeg", attachmentMessage.AttachmentContentType);
        Assert.True(attachmentMessage.AttachmentSizeBytes > 0);
        Assert.Contains(attachmentMessage.Id, storage.Saved);

        // Read receipt marks the earlier outbound message as Read.
        var readTimestamp = new DateTimeOffset(Now).ToUnixTimeMilliseconds();
        var readBody = JsonSerializer.Serialize(new
        {
            @object = "page",
            entry = new object[]
            {
                new
                {
                    id = "page-a",
                    time = readTimestamp,
                    messaging = new object[]
                    {
                        new
                        {
                            sender = new { id = "psid-read" },
                            recipient = new { id = "page-a" },
                            timestamp = readTimestamp,
                            @read = new { watermark = readTimestamp, seq = 1 }
                        }
                    }
                }
            }
        });

        var readResult = await ingest.IngestAsync(readBody, Sign(sharedSecret, readBody));
        Assert.False(readResult.SignatureRejected);
        var readMessage = await harness.Db.AutomationFacebookMessages.IgnoreQueryFilters()
            .SingleAsync(m => m.ExternalMessageId == "mid-out-existing");
        Assert.Equal(FacebookMessageStatus.Read, readMessage.Status);
    }

    private static FacebookMessengerService CreateService(
        TestHarness harness,
        Guid userId,
        Guid? tenantId,
        IFacebookGraphClient graph,
        IFacebookAttachmentStorage storage) =>
        new(
            harness.Db,
            new TestCurrentUser(userId, tenantId, isHost: false),
            new TestClock(Now),
            graph,
            storage,
            Options.Create(new FacebookMessengerOptions()));

    private static string Sign(string secret, string body)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        return "sha256=" + Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(body))).ToLowerInvariant();
    }

    private sealed class TestCurrentUser(Guid? userId, Guid? tenantId, bool isHost) : ICurrentUserService
    {
        public Guid? UserId => userId;
        public string? UserName => "tester";
        public string? DisplayName => "Tester";
        public Guid? TenantId => tenantId;
        public string? TenantSlug => tenantId is null ? null : "tenant";
        public bool IsHost => isHost;
        public bool IsAuthenticated => true;
    }

    private sealed class TestClock(DateTime utcNow) : IDateTimeProvider
    {
        public DateTime UtcNow => utcNow;
    }

    private sealed class FakeGraphClient : IFacebookGraphClient
    {
        public string? SendMessageId { get; set; } = "mid-generated";
        public string? FailWith { get; set; }
        public string? LastText { get; private set; }
        public string? LastRecipientId { get; private set; }
        public string? LastPageId { get; private set; }
        public string? LastAttachmentType { get; private set; }
        public FacebookUserProfile? UserProfile { get; set; }
        public FacebookGraphAttachmentDownload? Download { get; set; }

        public Task<FacebookGraphSendResult> SendTextAsync(
            string pageAccessToken,
            string pageId,
            string recipientId,
            string text,
            CancellationToken cancellationToken = default)
        {
            LastPageId = pageId;
            LastRecipientId = recipientId;
            LastText = text;
            return Task.FromResult(FailWith is null
                ? new FacebookGraphSendResult(true, SendMessageId, null)
                : new FacebookGraphSendResult(false, null, FailWith));
        }

        public Task<FacebookGraphSendResult> SendAttachmentAsync(
            string pageAccessToken,
            string pageId,
            string recipientId,
            Stream content,
            string fileName,
            string contentType,
            string attachmentType,
            CancellationToken cancellationToken = default)
        {
            LastPageId = pageId;
            LastRecipientId = recipientId;
            LastAttachmentType = attachmentType;
            return Task.FromResult(FailWith is null
                ? new FacebookGraphSendResult(true, SendMessageId, null)
                : new FacebookGraphSendResult(false, null, FailWith));
        }

        public Task<FacebookGraphAttachmentDownload?> DownloadAttachmentAsync(
            string url,
            string? pageAccessToken,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Download);

        public Task<FacebookUserProfile?> GetUserProfileAsync(
            string userId,
            string pageAccessToken,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(UserProfile);
    }

    private sealed class FakeAttachmentStorage : IFacebookAttachmentStorage
    {
        private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);
        public HashSet<Guid> Saved { get; } = [];

        public async Task<string> SaveAsync(
            Guid tenantId,
            Guid messageId,
            string fileName,
            Stream content,
            CancellationToken cancellationToken = default)
        {
            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            var path = $"{tenantId:N}/{messageId:N}/{fileName}";
            _files[path] = buffer.ToArray();
            Saved.Add(messageId);
            return path;
        }

        public Task<Stream?> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            return Task.FromResult<Stream?>(
                _files.TryGetValue(storagePath, out var bytes) ? new MemoryStream(bytes) : null);
        }

        public Task DeleteAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            _files.Remove(storagePath);
            return Task.CompletedTask;
        }
    }
}


