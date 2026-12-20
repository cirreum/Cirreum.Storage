namespace Cirreum.Storage;

/// <summary>
/// Operations on a blob.
/// </summary>
/// <remarks>
/// Operations that change the blob are made under the lease the context holds, if any, unless the
/// conditions of the caller name another one.
/// </remarks>
public static class StorageBlobExtensions {

	/// <summary>
	/// Uploads a file.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="sourceFilePath">The full path of the file to upload.</param>
	/// <param name="overwrite">
	/// <see langword="true"/> to replace an existing blob, including its metadata;
	/// <see langword="false"/> to fail when the blob exists.
	/// </param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadFileAsync(this CloudStorageContext context,
		string sourceFilePath,
		bool overwrite,
		CancellationToken token = default)
		=> context.UploadFileAsync(sourceFilePath, Simple(overwrite), token);

	/// <summary>
	/// Uploads a file with metadata.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="sourceFilePath">The full path of the file to upload.</param>
	/// <param name="overwrite">
	/// <see langword="true"/> to replace an existing blob, including its metadata;
	/// <see langword="false"/> to fail when the blob exists.
	/// </param>
	/// <param name="metaData">The metadata to store with the blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadFileAsync(this CloudStorageContext context,
		string sourceFilePath,
		bool overwrite,
		IDictionary<string, string> metaData,
		CancellationToken token = default)
		=> context.UploadFileAsync(sourceFilePath, Simple(overwrite) with { Metadata = metaData }, token);

	/// <summary>
	/// Uploads a file. An existing blob is replaced, unless the conditions in
	/// <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="sourceFilePath">The full path of the file to upload.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadFileAsync(this CloudStorageContext context,
		string sourceFilePath,
		UploadBlobOptions options,
		CancellationToken token = default) {
		ArgumentException.ThrowIfNullOrWhiteSpace(sourceFilePath);
		ArgumentNullException.ThrowIfNull(options);
		var blobId = context.EnsureBlob();
		return context.Storage.UploadFileAsync(context.ContainerId, blobId, sourceFilePath, UnderLease(context, options), token);
	}

	/// <summary>
	/// Uploads a string, encoded as UTF-8.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="content">The content to upload.</param>
	/// <param name="overwrite">
	/// <see langword="true"/> to replace an existing blob, including its metadata;
	/// <see langword="false"/> to fail when the blob exists.
	/// </param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadContentAsync(this CloudStorageContext context,
		string content,
		bool overwrite,
		CancellationToken token = default)
		=> context.UploadContentAsync(content, Simple(overwrite), token);

	/// <summary>
	/// Uploads a string, encoded as UTF-8. An existing blob is replaced, unless the conditions in
	/// <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="content">The content to upload.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadContentAsync(this CloudStorageContext context,
		string content,
		UploadBlobOptions options,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(content);
		ArgumentNullException.ThrowIfNull(options);
		var blobId = context.EnsureBlob();
		return context.Storage.UploadContentAsync(context.ContainerId, blobId, content, UnderLease(context, options), token);
	}

	/// <summary>
	/// Uploads a stream, from its current position.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="stream">The content to upload. It is not closed.</param>
	/// <param name="overwrite">
	/// <see langword="true"/> to replace an existing blob, including its metadata;
	/// <see langword="false"/> to fail when the blob exists.
	/// </param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadStreamAsync(this CloudStorageContext context,
		Stream stream,
		bool overwrite,
		CancellationToken token = default)
		=> context.UploadStreamAsync(stream, Simple(overwrite), token);

	/// <summary>
	/// Uploads a stream, from its current position. An existing blob is replaced, unless the
	/// conditions in <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="stream">The content to upload. It is not closed.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	public static Task<string?> UploadStreamAsync(this CloudStorageContext context,
		Stream stream,
		UploadBlobOptions options,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(stream);
		ArgumentNullException.ThrowIfNull(options);
		var blobId = context.EnsureBlob();
		return context.Storage.UploadStreamAsync(context.ContainerId, blobId, stream, UnderLease(context, options), token);
	}

	/// <summary>
	/// Downloads the blob to a file. An existing file is replaced.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="destinationFilePath">The full path of the file to write.</param>
	/// <param name="options">The options for the download.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static Task DownloadFileAsync(this CloudStorageContext context,
		string destinationFilePath,
		DownloadBlobOptions? options = null,
		CancellationToken token = default) {
		ArgumentException.ThrowIfNullOrWhiteSpace(destinationFilePath);
		var blobId = context.EnsureBlob();
		return context.Storage.DownloadFileAsync(context.ContainerId, blobId, destinationFilePath, options, token);
	}

	/// <summary>
	/// Downloads the blob to a stream, such as the body of a response.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="destination">The stream to write to. It is not closed.</param>
	/// <param name="options">The options for the download.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static Task DownloadStreamAsync(this CloudStorageContext context,
		Stream destination,
		DownloadBlobOptions? options = null,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(destination);
		var blobId = context.EnsureBlob();
		return context.Storage.DownloadStreamAsync(context.ContainerId, blobId, destination, options, token);
	}

	/// <summary>
	/// Gets the metadata of the blob.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The metadata, which is empty when the blob has none.</returns>
	public static Task<IDictionary<string, string>> GetMetaDataAsync(this CloudStorageContext context,
		CancellationToken token = default) {
		var blobId = context.EnsureBlob();
		return context.Storage.GetMetaDataAsync(context.ContainerId, blobId, token);
	}

	/// <summary>
	/// Replaces the metadata of the blob.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="metadata">The metadata to set.</param>
	/// <param name="conditions">The conditions for the change.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	/// <remarks>
	/// In a container that keeps versions this creates a new version, and the tags of the blob do
	/// not carry over to it.
	/// </remarks>
	public static Task<string?> SetMetaDataAsync(this CloudStorageContext context,
		IDictionary<string, string> metadata,
		RequestBlobConditions? conditions = null,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(metadata);
		var blobId = context.EnsureBlob();
		return context.Storage.SetMetaDataAsync(context.ContainerId, blobId, metadata, context.UnderLease(conditions), token);
	}

	/// <summary>
	/// Replaces the tags of the blob, where the provider supports them.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="tags">The tags to set.</param>
	/// <param name="conditions">The conditions for the change.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static Task SetTagsAsync(this CloudStorageContext context,
		IDictionary<string, string> tags,
		RequestBlobConditions? conditions = null,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(tags);
		var blobId = context.EnsureBlob();
		return context.Storage.SetTagsAsync(context.ContainerId, blobId, tags, context.UnderLease(conditions), token);
	}

	/// <summary>
	/// Determines whether the blob exists.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static Task<bool> ExistsAsync(this CloudStorageContext context,
		CancellationToken token = default) {
		var blobId = context.EnsureBlob();
		return context.Storage.ExistsAsync(context.ContainerId, blobId, token);
	}

	/// <summary>
	/// Deletes the blob, if it exists, including its snapshots.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <remarks>
	/// Further operations on this context throw an <see cref="InvalidOperationException"/>. The
	/// container can still be used, also for a new blob with the same id.
	/// </remarks>
	public static Task DeleteBlobAsync(this CloudStorageContext context,
		CancellationToken token = default)
		=> DeleteBlobCoreAsync(context, null, token);

	/// <summary>
	/// Deletes the blob, if it exists and the conditions hold, including its snapshots.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="conditions">The conditions for the deletion.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <remarks>
	/// Further operations on this context throw an <see cref="InvalidOperationException"/>. The
	/// container can still be used, also for a new blob with the same id.
	/// </remarks>
	public static Task DeleteBlobAsync(this CloudStorageContext context,
		RequestBlobConditions conditions,
		CancellationToken token = default) {
		ArgumentNullException.ThrowIfNull(conditions);
		return DeleteBlobCoreAsync(context, conditions, token);
	}

	private static async Task DeleteBlobCoreAsync(CloudStorageContext context,
		RequestBlobConditions? conditions,
		CancellationToken token) {
		var blobId = context.EnsureBlob();
		await context.Storage.DeleteBlobAsync(context.ContainerId, blobId, context.UnderLease(conditions), token);
		context.OnBlobDeleted();
	}

	private static UploadBlobOptions Simple(bool overwrite)
		=> new() { RequestConditions = overwrite ? null : new() { IfNoneMatch = "*" } };

	// The options of the caller are left as they were
	private static UploadBlobOptions UnderLease(CloudStorageContext context, UploadBlobOptions options)
		=> context.LeaseId is null
			? options
			: options with { RequestConditions = context.UnderLease(options.RequestConditions) };

}