# D-54: Keep private backoffice data out of browser caches

## Status
Accepted

## Decision
The admin PWA precaches only the versioned application shell. API requests remain network-only. Sign-out and session invalidation delete Cache Storage entries and discoverable IndexedDB databases before another user can use the browser.

## Context
The admin app handles customer, order, and inventory data. A network-first cache for authenticated API responses could expose a prior user's information offline or after sign-out. The current app has no public admin API surface that needs offline API reads.

## Consequences
The UI shell can start offline, while data-dependent screens require a connection. Offline action queues, retries, and background sync need a separate idempotent contract and must not store bearer or refresh tokens.
