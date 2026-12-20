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
- `CloudStorageContext.Storage` is public, so that a provider can offer what only that provider has.
- `DeleteBlobAsync` accepts conditions.
- `CreateIfNotExistsAsync` and `DeleteContainerAsync` accept a `CancellationToken`.

### Changed

- Targets `net11.0`.
- `WithBlob` returns a new context, so one container context works for any number of blobs. It used to change the context, and
  throw for a second blob.
- `ICloudStorageClient` has one method for each kind of upload. The overloads with `overwrite` are extensions on it.
- The conditions of `SetMetaDataAsync` and `SetTagsAsync` are optional.
- `UploadBlobOptions`, `DownloadBlobOptions`, `TransferValidationOptions` and the conditions are records.
- Blank ids are refused with an `ArgumentException` where they are given, rather than by the first operation.

### Removed

- Blob leases: `AcquireLeaseAsync`, `RenewLeaseAsync`, `ReleaseLeaseAsync`, `BreakLeaseAsync` and `LeaseInfo`. Not every
  provider has them. They could not be renewed or released before, because the id of the lease was not passed on.
- `RequestBlobConditions`, with its `LeaseId` and `TagConditions`. Every operation takes `BlobConditions`.
- `StorageChecksumAlgorithm.StorageCrc64`, which only Azure has. Use `Auto`.
- `TransferOptions.InitialTransferLength` and `MaximumTransferLength`. Use `InitialTransferSize` and `MaximumTransferSize`.

### Fixed

- `DeleteBlobsAsync` with a blank prefix deleted every blob in the container. It now throws an `ArgumentException`.
- After a blob was deleted, its container could not be used for another one.
- A file uploaded with metadata and `overwrite: false` is sent as one request, so a failure cannot leave the blob without its
  metadata.

See [MIGRATION-v2.md](MIGRATION-v2.md).
