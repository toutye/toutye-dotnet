# Changelog

## 1.1.0 - 2026-12-22

- New: `Campaigns.CancelAsync` stops a scheduled, running or paused campaign.
- New: `Campaigns.ListAsync` and `Templates.ListAsync` are paged (`Limit`, `Before`, `BeforeId`, `HasMore`); `ListAutoPagingAsync` for templates, campaigns, numbers and webhook endpoints.
- New: `ContactListParams.Erased` lists the people whose data was erased; `Contact.ErasedAt` says when.
- New: `Consent` on a message, and `RemoveFields` in `ContactUpdateParams`.
- New events: `ContactErasedEvent` and `ContactBlockLiftedEvent`. Every event carries `Livemode`.
- New fields: `HasMore` on a conversation, `Mode` on a webhook endpoint, `StopReason` on a campaign, `Username` on a contact, `NewPeoplePerDay`, `NewPeopleLeft` and `LimitKnown` on a number, `NumberId` and `ClientRef` on message events, and `Deleted.EventsNotSent` for a webhook endpoint.
- Changed types: a contact's `Phone`, and `From` in `message.received`, are marked as possibly null, as the API already sends them for a person who shares no phone.
- `Files.UploadAsync` guesses the content type from the file name when you give none.
- Fixed: `Messages.SendBatchAsync` with your own key sent the messages again when called twice: the library gave each message a new random key. The call's key now covers every message without a key of its own.
- Fixed: a key in `RequestOptions` replaces a different one in the message; the API used the message's.
- Fixed: an idempotency key on a call other than a send no longer makes it retried. The API reads no key there, so a retry could act twice.
- Fixed: a `message.failed` event whose error code is a number can be read.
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
