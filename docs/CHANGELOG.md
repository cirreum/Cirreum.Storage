# Cirreum.Storage Changelog

All notable changes to **Cirreum.Storage** are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

For detailed migration steps on major version bumps, see the per-version migration
guides linked at the bottom of each entry.

---

## [Unreleased]

### Added

- `ListBlobsAsync` lists the blobs in a container, with their size, content type, last change and ETag.
- `DownloadStreamAsync` downloads a blob to a stream.
- `UploadBlobOptions.ContentType`.
- `CloudStorageContext.LeaseId`, and `WithLease` to continue under a lease that was acquired elsewhere.
- `DeleteBlobAsync` accepts conditions. A leased blob can only be deleted with the id of its lease.
- `CreateIfNotExistsAsync` and `DeleteContainerAsync` accept a `CancellationToken`.

### Changed

- Targets `net11.0`.
- `WithBlob` returns a new context, so one container context works for any number of blobs. It used to change the context, and
  throw for a second blob.
- A context remembers the lease it acquires. Uploads, changes to metadata and tags, and the deletion of the blob are made
  under it.
- `ICloudStorageClient.RenewLeaseAsync` and `ReleaseLeaseAsync` take the id of the lease.
- `ICloudStorageClient` has one method for each kind of upload. The overloads with `overwrite` are extensions on it.
- The conditions of `SetMetaDataAsync` and `SetTagsAsync` are optional.
- `UploadBlobOptions`, `DownloadBlobOptions`, `TransferValidationOptions` and the conditions are records.
- Blank ids are refused with an `ArgumentException` where they are given, rather than by the first operation.

### Removed

- `TransferOptions.InitialTransferLength` and `MaximumTransferLength`. Use `InitialTransferSize` and `MaximumTransferSize`.

### Fixed

- A lease could not be renewed or released, because its id was not passed on.
- `DeleteBlobsAsync` with a blank prefix deleted every blob in the container. It now throws an `ArgumentException`.
- After a blob was deleted, its container could not be used for another one.
- A file uploaded with metadata and `overwrite: false` is sent as one request, so a failure cannot leave the blob without its
  metadata.

See [MIGRATION-v2.md](MIGRATION-v2.md).
