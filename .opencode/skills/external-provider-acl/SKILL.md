---
name: external-provider-acl
description: Implement an external provider integration under Infrastructures/ACLs as an anti-corruption layer, asking for the consumer contract before writing code. Use when a request includes provider work (Refit, settings, DTOs, resilience).
---

# External provider ACL

## When to use

- A request explicitly asks to integrate an external provider (civil registry, SMS, payment gateway,
  shipping API).
- A contract created by `feature-slice` under `Contracts/Features/{FeatureNameForACL}/` must now be
  implemented.

## Refuse when

- **The contract is missing.** Ask for it before writing anything: which module consumes it, the
  `Handle` signature, request/response fields, and the failure semantics. Do not invent an endpoint,
  a payload or a credential.
- `module-structure-validation` returned `BLOCKED`.
- The work needs a real credential, certificate or provider password inside the repository.
- The request asks for a provider-to-provider dependency or for reaching into another module's domain.

## Procedure

1. Confirm the contract with the requester and reopen it on disk. It is the only allowed input shape.
2. Create the provider project `Infrastructures/ACLs/{ProviderName}/{ProviderName}.csproj`. It references
   `Shared/Shared` only. The consuming module references this project; no module references another module.
3. `Settings.cs`: an options class for the provider (base address, timeout, API key name, retry policy),
   bound from configuration and validated at startup. Never hard-code an endpoint or a secret.
4. `Registration.cs`: a public extension method on `IServiceCollection` that binds the settings, registers
   the Refit client and Polly policies as best practice (timeout, retry with jitter, circuit breaker),
   and registers the ACL implementation against the consumer contract. Accept an `IConfiguration`/section
   name parameter; do not read configuration statically.
5. `Contracts/I{FeatureNameOfProvider}RefitApi.cs`: the Refit interface, one method per provider operation,
   with `[Get]`/`[Post]` attributes and cancellation, returning provider DTOs.
6. `Contracts/DTOs/`: request and response records per provider feature. They stay private to the ACL and
   are never exposed to the domain or to the module contract.
7. `Features/{FeatureNameForAcl}.cs`: `internal sealed class` implementing the consumer contract. Map
   provider DTOs to the contract response, translate provider failures into the contract's failure shape,
   and never leak provider types upward.
8. Keep the domain independent of Refit, `HttpClient` and provider DTOs. Log through `ILogger<T>` per
   `structured-logging`; do not log payloads, tokens or personal data.
9. Wire the extension method from the host composition root or the consuming module's registration,
   exactly once.

## Verify

- Build the provider project and the consuming module.
- Confirm the contract is implemented: `grep` the interface name for one implementation.
- Confirm no secret, base address or credential literal appears in the diff.
- Report the configuration keys the deployment must supply, without their values.

## Bounded scan

Read only: the consumer contract folder, the consuming module's `Registration.cs`, the host composition
root, `Shared/Shared/Contracts`, the provider documentation if one exists in `docs/tech/`, and the
documentation reached through the index chain. Do not scan other modules or generate unrelated ACLs.
When the request says `refactor`, scan only the named ACL.
