# Cirreum.Storage v1 → v2 Migration

## Why v2

v2 is the package's move to .NET 11. It also keeps only what every cloud can do, lets one container context
serve many blobs, and adds listing, downloading to a stream and content types.

## Breaking Changes — Find/Replace Table

| Removed or changed | Replace with |
|---|---|
| `net10.0` | `net11.0`. A `net10.0` application stays on 1.x. |
| `container.WithBlob(id);` followed by calls on `container` | `var blob = container.WithBlob(id);` and calls on `blob` |
| `TransferOptions.InitialTransferLength`, `MaximumTransferLength` | `InitialTransferSize`, `MaximumTransferSize` |
| `DeleteBlobsAsync("")` to empty a container | `DeleteContainerAsync()`, or list the blobs and delete each one |
| `RequestBlobConditions` | `BlobConditions` |
| `LeaseId`, `TagConditions`, `AcquireLeaseAsync` and the other lease methods | Removed: see "Blob leases" below |
| `StorageChecksumAlgorithm.StorageCrc64` | `StorageChecksumAlgorithm.Auto` |
| Catching `InvalidOperationException` for a blank id | `ArgumentException`, thrown by `UseContainer` and `WithBlob` |

## Migration Walkthrough

### Applications

1. Target `net11.0` and use the .NET 11 SDK.
2. Search for `WithBlob` where the result is not used. The context it is called on no longer changes, so a later blob
   operation on it throws "No blob was chosen".

   ```csharp
   // v1
   var context = storage.UseContainer("invoices");
   context.WithBlob("1001.pdf");
   await context.ExistsAsync();

   // v2
   var blob = storage.UseContainer("invoices").WithBlob("1001.pdf");
   await blob.ExistsAsync();
   ```

### Blob leases

Blob leases are a feature of Azure, so they are no longer part of this package. Choose by what the lease was for:

- **Not losing the change of someone else:** use the ETag, with `BlobConditions.IfMatch`.
- **Letting only one worker do a job:** use a lease from `Cirreum.Coordination`.
- **A lease on the blob itself:** this belongs in the package of the provider. Until it offers one, use the client of the
  provider with `UsingClientAsync`.

### Storage providers

| v1 | v2 |
|---|---|
| `UploadFileAsync(…, bool overwrite)`, also with `metaData` | Removed. `UploadFileAsync(…, UploadBlobOptions)` receives `IfNoneMatch = "*"` for `overwrite: false`. |
| `UploadContentAsync(…, bool overwrite)`, `UploadStreamAsync(…, bool overwrite)` | Removed, in the same way |
| `AcquireLeaseAsync`, `RenewLeaseAsync`, `ReleaseLeaseAsync`, `BreakLeaseAsync` | Removed. Offer them as extension methods on `CloudStorageContext`, if the provider has leases. |
| `DeleteBlobAsync(containerId, blobId, token)` | `DeleteBlobAsync(containerId, blobId, conditions, token)` |
| `CreateIfNotExistsAsync(containerId)`, `DeleteContainerAsync(containerId)` | The same with a `CancellationToken` |
| — | `ListBlobsAsync(containerId, prefix, token)` |
| — | `DownloadStreamAsync(containerId, blobId, destination, options, token)` |
| — | `UploadBlobOptions.ContentType` |

A provider must apply every condition, or throw `NotSupportedException`. That includes a type derived from `BlobConditions`
that it does not know.

## What Didn't Change

- `UseContainer(…).WithBlob(…)` and the operations on the result.
- `UsingClientAsync`, to use the client of the provider.
- Failures of the service are thrown as the exception type of the provider.

## Downstream Package Impact

Every storage provider implements the new contract and moves to `net11.0` with its own major.
