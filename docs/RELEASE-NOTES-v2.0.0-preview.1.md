# Cirreum.Storage 2.0.0-preview.1 — what every cloud can do, on .NET 11

The first preview of Cirreum.Storage 2.0.0.

## What's in this preview

**Targets `net11.0`.** `net10.0` applications stay on 1.x, which continues to be serviced.

**Only what every cloud can do.** Blob leases, tag conditions and Azure's own checksum are no longer part of the package,
so code that only references it runs on any provider. A provider can offer its extras as methods on the same contexts.

**One container, many blobs.** `WithBlob` returns a new context, so a container context can be kept, used in a loop and
shared between threads.

**New operations.** List the blobs in a container, download to a stream, and store a content type.

**Safer deletes.** Deleting by prefix requires one. Before, a blank prefix deleted every blob in the container.

**A smaller contract for providers.** One method for each kind of upload. There are no lease methods to implement, and a
provider must apply every condition it is given.

## Compatibility

Breaking for applications that use blob leases or ignore the result of `WithBlob`, and for storage providers: see
[MIGRATION-v2.md](MIGRATION-v2.md). This is a prerelease; the 2.0.0 surface may still change before GA.

## See also

- [MIGRATION-v2.md](MIGRATION-v2.md)
- [CHANGELOG.md](CHANGELOG.md) — `[Unreleased]` collects every 2.0.0 change across the previews.
