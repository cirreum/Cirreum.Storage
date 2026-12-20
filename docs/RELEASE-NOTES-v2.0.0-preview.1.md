# Cirreum.Storage 2.0.0-preview.1 — leases that work, on .NET 11

The first preview of Cirreum.Storage 2.0.0.

## What's in this preview

**Targets `net11.0`.** `net10.0` applications stay on 1.x, which continues to be serviced.

**Leases work.** A context remembers the lease it acquires and makes its changes under it. It can renew and release the
lease, and `WithLease` continues under one that was acquired elsewhere.

**One container, many blobs.** `WithBlob` returns a new context, so a container context can be kept, used in a loop and
shared between threads.

**New operations.** List the blobs in a container, download to a stream, and store a content type.

**Safer deletes.** Deleting by prefix requires one. Before, a blank prefix deleted every blob in the container.

**A smaller contract for providers.** One method for each kind of upload. A provider must apply every condition it is given.

## Compatibility

Breaking for applications that ignore the result of `WithBlob`, and for storage providers: see
[MIGRATION-v2.md](MIGRATION-v2.md). This is a prerelease; the 2.0.0 surface may still change before GA.

## See also

- [MIGRATION-v2.md](MIGRATION-v2.md)
- [CHANGELOG.md](CHANGELOG.md) — `[Unreleased]` collects every 2.0.0 change across the previews.
