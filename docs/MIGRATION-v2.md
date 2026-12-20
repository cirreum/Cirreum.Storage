# Cirreum.Storage v1 → v2 Migration

## Why v2

v2 is the package's move to .NET 11. It also makes leases work, lets one container context serve many blobs, and adds
listing, downloading to a stream and content types.

## Breaking Changes — Find/Replace Table

| Removed or changed | Replace with |
|---|---|
| `net10.0` | `net11.0`. A `net10.0` application stays on 1.x. |
| `container.WithBlob(id);` followed by calls on `container` | `var blob = container.WithBlob(id);` and calls on `blob` |
| `TransferOptions.InitialTransferLength`, `MaximumTransferLength` | `InitialTransferSize`, `MaximumTransferSize` |
| `DeleteBlobsAsync("")` to empty a container | `DeleteContainerAsync()`, or list the blobs and delete each one |
| A lease id kept by the application and put in `RequestBlobConditions` | Nothing: the context sends its own lease. An id you set is still used. |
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

3. Where leases are used, keep the context that acquired the lease and use it for the changes. In another process, use
   `WithLease(leaseId)`.

### Storage providers

| v1 | v2 |
|---|---|
| `UploadFileAsync(…, bool overwrite)`, also with `metaData` | Removed. `UploadFileAsync(…, UploadBlobOptions)` receives `IfNoneMatch = "*"` for `overwrite: false`. |
| `UploadContentAsync(…, bool overwrite)`, `UploadStreamAsync(…, bool overwrite)` | Removed, in the same way |
| `RenewLeaseAsync(containerId, blobId, conditions, token)` | `RenewLeaseAsync(containerId, blobId, leaseId, conditions, token)` |
| `ReleaseLeaseAsync(containerId, blobId, token)` | `ReleaseLeaseAsync(containerId, blobId, leaseId, token)` |
| `DeleteBlobAsync(containerId, blobId, token)` | `DeleteBlobAsync(containerId, blobId, conditions, token)` |
| `CreateIfNotExistsAsync(containerId)`, `DeleteContainerAsync(containerId)` | The same with a `CancellationToken` |
| — | `ListBlobsAsync(containerId, prefix, token)` |
| — | `DownloadStreamAsync(containerId, blobId, destination, options, token)` |
| — | `UploadBlobOptions.ContentType` |

A provider must apply every condition, including `LeaseId` and `TagConditions`, or throw `NotSupportedException`.

## What Didn't Change

- `UseContainer(…).WithBlob(…)` and the operations on the result.
- `UsingClientAsync`, to use the client of the provider.
- Failures of the service are thrown as the exception type of the provider.

## Downstream Package Impact

Every storage provider implements the new contract and moves to `net11.0` with its own major.
