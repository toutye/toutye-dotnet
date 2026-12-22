# Changelog

## Unreleased

- The webhook example answers the `endpoint.verification` challenge, so an address can be verified.
- Keys are shown as they are: `tt_live_` and `tt_test_`.
- `ToutyeClientOptions.StagingBaseUrl` is gone: that address does not exist.

## 1.0.0 - 2026-12-09

First release.

- `ToutyeClient` with every API resource: messages, contacts, conversations, templates, campaigns, files, account, numbers, wallet, pricing, webhook endpoints and events.
- Auto-paging with `ListAutoPagingAsync` for messages, contacts, conversations and events.
- Automatic retries of safe requests with backoff and `Retry-After`; idempotency keys on every send.
- Typed errors (`ToutyeException` and subclasses).
- `Webhook.Verify` for signed webhook deliveries, returning typed events.
- Targets net8.0 and netstandard2.0.
