# Changelog

## 1.0.0

- One event shape everywhere: `EventObject`, grouped into `Page`, `Visitor`
  (with `Ai`), `Risk`, `Signals`, `Device`, `Sdk`, `Network` and `Velocity`.
  Every key is always sent; a key with no value is null, and a body missing a
  key is refused as a `FingerlyException`.
- `Events.GetAsync` returns `EventRead`: the event, `HasDocument`,
  `ConsumedAt` and `Document`. `Events.ListAsync` returns `EventList`: `Rows`
  of events, `Page` and `PageSize`.
- `EventSignals` has a property per group, each an `EventSignalGroup` with
  `Result`, `Confidence`, `Partial`, `Reason` and the `Fired` signals and
  their weights. A group added later is kept in `Other`; `Get` reads any
  group by name.
- `Webhooks.Parse` reads the data by type: `WebhookEvent.Event` for
  `identification.completed` and `visitor.suspect`, `WebhookEvent.Refusal`
  for `identification.refused`, and `Data` as it arrived for every type.
- `Events.VerifyAsync` reports `unidentifiable` when `Visitor.Identifiable` is
  false and `unscored` when `Risk` is null.
- `Anonymities` names what an address is, with `Anonymities.None` for an
  ordinary address, `StateReasons` names why an event is unavailable, and the
  instrumentation group and signal are `Signals.InstrumentationDetected` and
  `Signals.Instrumentation`.
- The API is stable from this release: keys, groups and values can be added,
  never renamed or removed, and every value from a closed set stays a string,
  so a value added later still reads.
- With allowed origins set, the proxy answers a preflight from any other
  origin, and an `OPTIONS` without an `Origin`, with `405`.
- An entry of `AllowedOrigins` may end in a slash.

## 0.9.0

- `Event.Checks` says what each signal group concluded on the event: a
  `Check` per group, with `Result` (`found`, `not_found` or `not_checked`,
  named by the new `CheckResults`), `Confidence` when found, `Partial` when
  some of the group's checks could not run, and `Reason` when not checked
  (named by the new `CheckReasons`, open to reasons added later). `Checks` has
  a property per group, and keeps a group added after this release in
  `Checks.Other`.
- `Event.Visitor` holds when the visitor was first and last seen in the
  project, and `Event.Velocity` counts identifications of the visitor and of
  the address over the last five minutes, hour and day.
- `Velocity.DistinctNetworks` and `Velocity.DistinctCountries` count the
  distinct networks (an IPv4 /24 or an IPv6 /40) and countries the visitor came
  from over the same windows, this request included, exact to the minute.
  Networks stop at 48, meaning 48 or more, and countries at 16, meaning 16 or
  more. A visitor on both IPv4 and IPv6, or behind a relay that rotates
  addresses, counts each network it used.
- An event carries one trigger per signal. `EventTrigger.Signal` is the
  signal, such as `vpn_public`, and the new `EventTrigger.Group` is the group
  it was scored under, such as `vpn`. Compare `Group` to ask about a group.
- Every new field is optional, so this release also reads a server that does
  not send them.

## 0.8.0

- `AiAgentIds.AnchorBrowser` and `AiProviders.AnchorBrowser` (`anchor-browser`)
  name Anchor Browser, a cloud browser that signs the requests of its sessions
  that turn Web Bot Auth on. Like `AiAgentIds.Browserbase`, the identifier names
  the platform, not the agent driving it.

## 0.7.0

- `AiAgent.Id` and `AiAgent.Provider` are fixed identifiers, such as
  `chatgpt-agent` and `openai`, named by the new `AiAgentIds` and
  `AiProviders`. Code compares these; `AiAgent.Name` and the new
  `AiAgent.ProviderName` (`OpenAI`) are display text. `Id` and `Provider` are
  null for an agent that did not name itself. `Id` names a claim, so a decision
  to let an agent in also checks that `Verification.Result` is
  `AiVerificationResults.Pass`.
- `EventListOptions.AiAgent` filters the list by one agent, and
  `EventListOptions.AiProvider` now takes a provider identifier instead of a
  label. The server rejects a value it does not know.

## 0.6.0

- Names every fixed value that had no constant yet: `Browsers`,
  `OperatingSystems`, `SdkPlatforms`, `RiskSources`, `RefusalReasons`,
  `RateLimitScopes` and `BillingStatuses`.
- An event's agent names apps, crawlers, AI agents and tools as well as
  browsers, so it stays a string: compare it with the browser constants and let
  any other name through.

## 0.5.4

- Names the `private_recurrence` signal, in the `incognito_mode` group: private
  visits that look alike keep coming back more often than usual.

## 0.5.3

- `EventTrigger.Group` is removed: event reads never send it, so it was
  always null. `Signal` is the signal group; the detectors are in the
  archived document's `risk.triggers`.

## 0.5.2

- Names the Android `private_profile` signal: the app runs in a private or
  secure space of the phone, which is not a clone.

## 0.5.1

- Names the Android `bootloader_unlocked` signal and its group.

## 0.5.0

- `Event.Ai` (`AiAgent`, with `AiVerification`) describes the AI agent behind
  an event whose `VisitorKind` is `ai_bot`: its name, operator, purpose,
  runtime, whether it named itself, and whether that name was confirmed. New
  named values: `AiPurposes`, `AiRuntimes`, `AiVerificationMethods` and
  `AiVerificationResults`.
- `EventListOptions` filters the list by `Kind`, `AiProvider` and `AiPurpose`.
- `Signals.AiSpoofed` and `Signals.IdentityObfuscated` name the two new
  signals; `Signals.VpnTimezone` is gone, as the server no longer sends it.
- The proxy forwards the `Signature`, `Signature-Input` and
  `Signature-Agent` headers when they are header-safe and at most 4096 bytes.
- `fingerly.Agents.ReportSightingsAsync` reports up to 200 requests your
  server served and answers what sent each one, so AI crawlers that never run
  a page's JavaScript are seen. `FingerlyApiException.RateLimitScope` (see
  `RateLimitScopes`) says which limit refused a `429`.
- `AgentSightings` batches those reports in the background and remembers the
  answers, so `Lookup` tells your code what sent a request without waiting on
  the network. It never delays or fails a request: memory is bounded, every
  failure fails open, a rate limit pauses reporting for at most 24 hours
  whatever `Retry-After` says, and disposing it sends what is pending within 5
  seconds.
  Under ASP.NET Core, `AddFingerlyAgentSightings`, `UseFingerlyAgentSightings`
  and `sightings.Lookup(context)` wire it up. The path rules match the path
  within the application, also under `UsePathBase` and `Map`. A request
  whose method is over 4096 UTF-8 bytes is not reported, and a `Host` over
  4096 bytes is left out, so every field of a report is bounded.
- `VisitorKinds.Unknown` names the answer for a reported request the server
  could not use. It comes with ttl 0, so it is never remembered and that
  request stays `AgentAnswer.Unknown`; the rest of the batch is answered as
  usual. A `422` now means no item in the batch was usable.
- A `null` or missing value in an answer never reaches a member declared
  non-null: `AgentSightingsResult.RulesVersion`, `AgentSightingsResult.Items`
  and `AgentAnswer.VisitorKind` read as empty, a `null` answer reads as
  `AgentAnswer.Unknown` in its position, and a `null` entry in
  `EventPage.Rows` or `Event.Triggers` is left out.
- The README and `DeviceCheckService` describe one read and one write token
  per identification: a check-then-mark flow reads and writes on the same
  request id.

## 0.4.1

- Each `AttestSkippedReasons` constant describes when the SDK reports that
  reason on iOS and Android.
- The vendored OpenAPI contract (`contract/openapi.json`) declares the fixed
  string values the API sends as enums, synced from the server.

## 0.4.0

- Named constants for every closed string set the API sends: `Signals` (every
  signal group and detector), `SuspectLevels`, `Confidences`, `EventStates`,
  `Environments`, `Platforms`, `AnonymityNetworks`, `DeviceKinds`,
  `VisitorKinds`, `AttestationStates`, `AttestationStatuses`,
  `AttestSkippedReasons`, `WebhookEventTypes` and `WebhookEnvironments`, plus
  `VerifyReasons.Ok`. They are `const string`, so they work as `switch` labels
  and need nothing from the JSON source generator, and the properties stay
  `string`, so a value the server adds later still deserializes. The
  `EventTrigger.Signal…` constants are the same strings.
- `Event.AnonymityNetwork` documents `relay`, which the server already sends,
  and `Event.VisitorKind` documents its real values.

## 0.3.0

- Synced the v3 single-call ingest contract snapshot (`openapi.json` and
  `fixtures.json`), removing the retired supplement endpoint and
  `deferred_token`.
- Added `Event.Reason`, v3 `EventTrigger` anti-spoofing signal constants
  (`attestation_failed`, `attestation_downgrade`, `device_inconsistent`,
  `report_incomplete`, `probe_errors`, `fetch_metadata_missing`,
  `web_ticket_missing`, `web_ticket_invalid`, `tampering`, `custom_root_ca`,
  `secondary_user_profile`), optional
  `EventTrigger.Group`, and empty `VisitorId` (`""`) support for unidentifiable
  events.
- Enforced the v3 first-party proxy relay contract: sanitize-and-restore of
  validated `X-Fingerly-SDK-Platform`, `400 missing_origin` when both `Origin`
  and a validated native platform header are absent (never synthesizing
  `X-Fingerly-Origin`), forwarding `X-Fingerly-Host`, `Sec-Fetch-*` and
  `Sec-CH-UA-*`, and optional `AllowedOrigins` CORS preflight handling.
- Added `fingerly.DeviceCheck`: `QueryAsync` and `WriteAsync` spend the
  DeviceCheck token held for an iOS event to read or write the device's two
  bits, retrying only a `503` or a transport failure with the identical
  request. `DeviceCheckErrors` names the codes, and
  `FingerlyApiException.AppleStatus` carries Apple's status on
  `apple_rejected`.
- Added `fingerly.Events.VerifyAsync(requestId, VerifyOptions?)`, which reads
  an event and checks it exists, is recent (`MaxAgeSeconds`, 300 by default),
  carries the expected `Tag`, is identifiable and scored, then consumes it
  once, reporting the first failure as a `VerifyReasons` value; and
  `fingerly.Events.ConsumeAsync(requestId)`, which throws
  `FingerlyEventAlreadyConsumedException` (with `ConsumedAt`) on
  `409 event_already_consumed`.
- `FingerlyProxy` requires `ProxyKey` and checks the caller's public key on
  every request; it accepts no secret key and never sends one upstream.

## 0.2.0

- `Event.ProjectId` (`project_id`) is the Fingerly project an event belongs
  to, on single reads and list rows. It is null when the server does not send
  it.
- Webhook `data` for `identification.completed` and `visitor.suspect` (and
  `identification.refused` when the key was known) carries `project_id`; read
  it from `Data`.
- Events carry `IpNetwork` (`ip_network`), an IPv4 /24 or IPv6 /40, instead
  of `IpAddress`; the API no longer returns the address.
- `DeferredSignals` is removed: single-event reads no longer return the
  deferred report.
- `Document` is an allow-listed view of the archived submission, without raw
  signals, user agent or address.
- The vendored contract snapshot is refreshed.

## 0.1.0

First release: event reads, webhook verification and the same-origin proxy,
with ASP.NET Core middleware, endpoint routing and dependency injection.

Changes made before the first release, from the pre-release field test:

- One connection pool per process, with no cookie jar and no trace or baggage
  propagation; `AddFingerly`'s factory handler is configured the same way.
- `MapFingerlyProxy` maps an anonymous endpoint, so a fallback authorization
  policy cannot redirect signed-out visitors.
- An upstream timeout is `504 Gateway timeout`; any other upstream failure is
  `502 Bad gateway`; one line is logged per failure
  (`FingerlyProxyOptions.Log`, or the application's `ILogger` through
  `AddFingerlyProxy`). A visitor who disconnects ends the request quietly.
- Answers are capped at 4 MiB for any `HttpClient` and read whole under one
  deadline before being relayed.
- `ClientIp` must return exactly one IP address; `ProxyRequest.RemoteAddress`
  carries the connection's peer, filled by the middleware and the endpoint.
- The proxy path is matched exactly, against the raw request target.
- `FingerlyApiException.IsPending` for `404 event_pending`: the event was
  accepted and is still being recorded, so read again after `RetryAfter`
  seconds. `IsEventNotFound` still matches only `event_not_found` (never
  issued, or past retention).
- `FingerlyApiException.RetryAfter`, and the request id from `X-Request-Id`
  when the body has none; response bodies are never echoed.
- Webhook verification reads at most 32 signature candidates.
- `ToString()` of every SDK object redacts credentials; the options serialize
  without their keys.
- Both packages carry `README.md` and `LICENSE`.
- A supplied `HttpClient`'s own `Timeout` is `FingerlyTimeoutException`, and a
  failure raised by a handler you added is `FingerlyConnectionException` with
  the original as its cause. `AddFingerly` turns the factory's 100-second
  timeout off, so `FingerlyOptions.Timeout` is the only deadline.
- The proxy drops an upstream header value Kestrel could not write, rather
  than failing the response with a 500.
- A `Timeout` over 24 days is refused when the client or proxy is built.
