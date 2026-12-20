# Cirreum Storage Library

[![NuGet Version](https://img.shields.io/nuget/v/Cirreum.Storage.svg?style=flat-square)](https://www.nuget.org/packages/Cirreum.Storage/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Cirreum.Storage.svg?style=flat-square)](https://www.nuget.org/packages/Cirreum.Storage/)
[![GitHub Release](https://img.shields.io/github/v/release/cirreum/Cirreum.Storage?style=flat-square)](https://github.com/cirreum/Cirreum.Storage/releases)
[![.NET](https://img.shields.io/badge/.NET-11.0-003D8F?style=flat-square)](https://dotnet.microsoft.com/)

One way to work with cloud blob storage, whichever provider stores the blobs.

## Overview

This package contains the contract for a storage provider, `ICloudStorageClient`, and a fluent API on top of it. It has no
dependencies. The client itself comes from a provider package.

## Quick start

```csharp
var container = storage.UseContainer("invoices");
await container.CreateIfNotExistsAsync();

var blob = container.WithBlob("2026/1001.txt");
await blob.UploadContentAsync("Hello, World!", overwrite: true);
await blob.DownloadFileAsync(Path.Combine(Path.GetTempPath(), "1001.txt"));

await foreach (var found in container.ListBlobsAsync("2026/")) {
	Console.WriteLine($"{found.BlobId}: {found.Size} bytes");
}
```

`UseContainer` and `WithBlob` make no request. A container context never changes, so keep it and use it for as many blobs as
you like, also at the same time: `WithBlob` returns a new context for each of them.

## Uploading

A file, a string or a stream can be uploaded:

```csharp
await blob.UploadFileAsync("c:/temp/1001.pdf", overwrite: true);
await blob.UploadContentAsync("text", overwrite: true);
await blob.UploadStreamAsync(stream, overwrite: true);
```

With `overwrite: false` the upload fails when the blob exists. An upload that replaces a blob also replaces its metadata.

For everything else there are options:

```csharp
await blob.UploadFileAsync("c:/temp/1001.pdf", new UploadBlobOptions {
	ContentType = "application/pdf",
	Metadata = new Dictionary<string, string> { ["author"] = "Ada" },
	Tags = new Dictionary<string, string> { ["state"] = "final" },
	ProgressHandler = new Progress<long>(bytes => Console.WriteLine($"{bytes} bytes uploaded")),
	TransferOptions = new() { MaximumConcurrency = 4, MaximumTransferSize = 8 * 1024 * 1024 }
});
```

An upload with options replaces an existing blob, unless its conditions prevent it. `IfNoneMatch = "*"` is the same as
`overwrite: false`.

## Downloading

```csharp
await blob.DownloadFileAsync("c:/temp/1001.pdf");
await blob.DownloadStreamAsync(response.Body);
```

## Conditions

Conditions make an operation go ahead only when they hold. Use the ETag to be sure that nobody changed the blob in between:

```csharp
await blob.UploadContentAsync(changed, new UploadBlobOptions {
	RequestConditions = new() { IfMatch = etag }
});
```

## Deleting

```csharp
await blob.DeleteBlobAsync();
await container.DeleteBlobsAsync("2025/");
await container.DeleteContainerAsync();
```

- Deleting something that does not exist is not an error.
- `DeleteBlobsAsync` requires a prefix, so that it cannot delete everything by accident.
- A context cannot be used after its blob or container was deleted through it. The container can be used for other blobs, and
  for a new one with the same id.

## Working with more than one cloud

This package contains what every cloud can do. What only one of them has comes with the package of that provider, as more
methods on the same contexts. Code that only references this package therefore runs on any provider.

- **Verification:** leave `ChecksumAlgorithm` on `Auto`, and the provider uses the algorithm that suits it.
- **Changing a blob safely:** use `overwrite: false` for a new blob, and the ETag for an existing one.
- **Letting only one worker do a job:** use a lease that does not depend on the storage, such as the ones in
  `Cirreum.Coordination`.

Conditions on dates are not available for every operation on every provider. Where one is not, the operation throws
`NotSupportedException` rather than going ahead without it.

## Errors

- `ArgumentException`: an id, a path, a prefix or another argument is missing or blank.
- `InvalidOperationException`: the context has no blob, or stands for something it deleted.
- `NotSupportedException`: the provider cannot apply a condition or option it was given.
- Failures of the service are thrown as the exception type of the provider. For Azure that is `RequestFailedException`.

## Using the client of the provider

For what this API does not offer, use the client of the provider:

```csharp
await storage.UsingClientAsync<BlobServiceClient>(async client => {
	await client.GetPropertiesAsync();
});
```

## Writing a provider

Implement `ICloudStorageClient`. There is one method for each operation: the simple overloads above are built on them.

- Apply every condition you are given, and throw `NotSupportedException` for one you cannot apply. Never ignore it.
- That includes a type derived from `BlobConditions` that you do not know: it carries the conditions of another provider.
- Offer what only your provider has as extension methods on `CloudStorageContext`. Its `Storage` property is the client to
  check for. Leave out what another provider has too: that belongs in this package.
- Let the failures of the service through.
- Do not close a stream you are given.

---

**Cirreum Foundation Framework** - Layered simplicity for modern .NET
