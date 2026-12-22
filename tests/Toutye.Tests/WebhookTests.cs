using System;
using System.Collections.Generic;
using System.Text;
using Xunit;

namespace Toutye.Tests
{
    public class WebhookTests
    {
        private const string Secret = "whsec_test";
        private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(1_765_000_000);
        private static readonly WebhookVerifyOptions Options = new WebhookVerifyOptions { Now = () => Now };

        private const string Delivered = "{\"id\":\"evt_1\",\"type\":\"message.delivered\",\"created\":\"2026-12-09T10:00:00.000Z\",\"data\":{\"messageId\":\"msg_1\",\"conversationId\":null,\"to\":\"+1\",\"campaignId\":null,\"at\":\"2026-12-09T10:00:00.000Z\"}}";

        private static string Ts(long offset = 0) => (Now.ToUnixTimeSeconds() + offset).ToString();

        [Fact]
        public void GoodSignatureGivesTypedEvent()
        {
            var ts = Ts();
            var sig = "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(Delivered));
            var headers = new Dictionary<string, string> { ["toutye-timestamp"] = ts, ["TOUTYE-SIGNATURE"] = sig };
            var evt = Webhook.Verify(Encoding.UTF8.GetBytes(Delivered), headers, Secret, Options);
            var delivered = Assert.IsType<MessageDeliveredEvent>(evt);
            Assert.Equal("evt_1", delivered.Id);
            Assert.Equal("msg_1", delivered.Data.MessageId);
            Assert.Null(delivered.Data.ConversationId);
            Assert.Equal(new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero), delivered.Created);
        }

        [Fact]
        public void KnownSignatureVector()
        {
            // HMAC-SHA256("whsec_test", "1765000000.{}") computed independently (Python hmac).
            Assert.Equal("41ab0587bd54fb0a220f7463b1c7654c6abb2910d7d4bbd956d1c7bb7cb3a2f3", Webhook.Sign(Secret, "1765000000", Encoding.UTF8.GetBytes("{}")));
        }

        [Fact]
        public void BadSignatureIsRefused()
        {
            var e = Assert.Throws<SignatureException>(() => Webhook.Verify(Delivered, Ts(), "v1=" + new string('0', 64), Secret, Options));
            Assert.Equal("invalid_signature", e.Code);
            Assert.Equal(0, e.Status);
        }

        [Fact]
        public void TamperedBodyIsRefused()
        {
            var ts = Ts();
            var sig = "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(Delivered));
            Assert.Throws<SignatureException>(() => Webhook.Verify(Delivered.Replace("msg_1", "msg_2"), ts, sig, Secret, Options));
        }

        [Fact]
        public void OldTimestampIsRefused()
        {
            var ts = Ts(-301);
            var sig = "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(Delivered));
            var e = Assert.Throws<SignatureException>(() => Webhook.Verify(Delivered, ts, sig, Secret, Options));
            Assert.Equal("timestamp outside the tolerance", e.Message);
            var future = Ts(301);
            Assert.Throws<SignatureException>(() => Webhook.Verify(Delivered, future, "v1=" + Webhook.Sign(Secret, future, Encoding.UTF8.GetBytes(Delivered)), Secret, Options));
            var edge = Ts(-300);
            Assert.IsType<MessageDeliveredEvent>(Webhook.Verify(Delivered, edge, "v1=" + Webhook.Sign(Secret, edge, Encoding.UTF8.GetBytes(Delivered)), Secret, Options));
        }

        [Fact]
        public void RotatedSecretsAnyMatchAccepted()
        {
            var ts = Ts();
            var body = Encoding.UTF8.GetBytes(Delivered);
            var header = "v1=" + Webhook.Sign("whsec_old", ts, body) + " , v0=abc, v1=" + Webhook.Sign(Secret, ts, body);
            Assert.IsType<MessageDeliveredEvent>(Webhook.Verify(body, ts, header, Secret, Options));
            Assert.IsType<MessageDeliveredEvent>(Webhook.Verify(body, ts, header, "whsec_old", Options));
            Assert.Throws<SignatureException>(() => Webhook.Verify(body, ts, header, "whsec_other", Options));
        }

        [Fact]
        public void MissingOrBadHeadersAreRefused()
        {
            var body = Encoding.UTF8.GetBytes(Delivered);
            Assert.Throws<SignatureException>(() => Webhook.Verify(body, new Dictionary<string, string>(), Secret, Options));
            Assert.Throws<SignatureException>(() => Webhook.Verify(body, Ts(), null, Secret, Options));
            Assert.Throws<SignatureException>(() => Webhook.Verify(body, " ", "v1=00", Secret, Options));
            Assert.Throws<SignatureException>(() => Webhook.Verify(body, "12.5", "v1=00", Secret, Options));
        }

        [Fact]
        public void WebhookTestIsTyped()
        {
            var json = "{\"id\":\"evt_t\",\"type\":\"webhook.test\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"message\":\"A test.\"}}";
            var ts = Ts();
            var evt = Webhook.Verify(json, ts, "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(json)), Secret, Options);
            Assert.Equal("A test.", Assert.IsType<WebhookTestEvent>(evt).Data.Message);
        }

        [Fact]
        public void UnknownTypeIsUnknownEvent()
        {
            var json = "{\"id\":\"evt_t\",\"type\":\"future.thing\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"hello\":\"world\"}}";
            var ts = Ts();
            var evt = Webhook.Verify(json, ts, "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(json)), Secret, Options);
            var unknown = Assert.IsType<UnknownEvent>(evt);
            Assert.Equal("future.thing", unknown.Type);
            Assert.Equal("world", unknown.Data["hello"].GetString());
        }

        [Fact]
        public void TypedEventsParse()
        {
            var cases = new (string Json, Type Expected)[]
            {
                ("{\"id\":\"e\",\"type\":\"message.received\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"messageId\":\"m\",\"conversationId\":\"c\",\"from\":\"+1\",\"type\":\"text\",\"content\":{\"body\":\"hi\"},\"at\":\"2026-12-09T10:00:00Z\"}}", typeof(MessageReceivedEvent)),
                ("{\"id\":\"e\",\"type\":\"message.failed\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"messageId\":\"m\",\"conversationId\":null,\"to\":null,\"campaignId\":null,\"at\":\"2026-12-09T10:00:00Z\",\"error\":{\"code\":\"131026\",\"message\":null}}}", typeof(MessageFailedEvent)),
                ("{\"id\":\"e\",\"type\":\"contact.erased\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"contactId\":\"c\"}}", typeof(ContactErasedEvent)),
                ("{\"id\":\"e\",\"type\":\"contact.block_lifted\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"contactId\":\"c\",\"phone\":null,\"source\":\"console\",\"consent\":\"unknown\"}}", typeof(ContactBlockLiftedEvent)),
                ("{\"id\":\"e\",\"type\":\"wallet.low_balance\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"balanceMicros\":10,\"thresholdMicros\":20,\"currency\":\"XOF\"}}", typeof(WalletLowBalanceEvent)),
                ("{\"id\":\"e\",\"type\":\"contact.opted_out\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"contactId\":\"c\",\"phone\":\"+1\",\"source\":\"stop\"}}", typeof(ContactOptedOutEvent)),
                ("{\"id\":\"e\",\"type\":\"endpoint.verification\",\"created\":\"2026-12-09T10:00:00Z\",\"data\":{\"challenge\":\"abc\"}}", typeof(EndpointVerificationEvent)),
            };
            foreach (var (json, expected) in cases)
            {
                var ts = Ts();
                var evt = Webhook.Verify(json, ts, "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(json)), Secret, Options);
                Assert.IsType(expected, evt);
            }
        }

        [Fact]
        public void ErrorCodeIsReadAsNumberOrText()
        {
            foreach (var code in new[] { "131026", "\"131026\"" })
            {
                var json = "{\"id\":\"e\",\"type\":\"message.failed\",\"created\":\"2026-12-09T10:00:00Z\",\"livemode\":true,\"data\":{\"messageId\":\"m\",\"at\":\"2026-12-09T10:00:00Z\",\"error\":{\"code\":" + code + ",\"message\":\"x\"}}}";
                var ts = Ts();
                var failed = Assert.IsType<MessageFailedEvent>(Webhook.Verify(json, ts, "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(json)), Secret, Options));
                Assert.Equal("131026", failed.Data.Error.Code);
                Assert.True(failed.Livemode);
            }
        }

        [Fact]
        public void InvalidJsonAfterGoodSignatureIsInvalidPayload()
        {
            var json = "not json";
            var ts = Ts();
            var e = Assert.Throws<ToutyeException>(() => Webhook.Verify(json, ts, "v1=" + Webhook.Sign(Secret, ts, Encoding.UTF8.GetBytes(json)), Secret, Options));
            Assert.Equal("invalid_payload", e.Code);
            Assert.IsNotType<SignatureException>(e);
        }
    }
}
