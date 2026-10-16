# Cart features

The Cart service owns anonymous cart state and always resolves current product snapshots through `IProductSnapshotReader`; client-provided prices or names are never trusted. The cart identity is supplied in the `X-Cart-Id` header by the client session.
