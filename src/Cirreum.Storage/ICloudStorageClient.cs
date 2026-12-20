namespace Cirreum.Storage;

/// <summary>
/// A client for cloud blob storage, such as Azure Blob Storage or Amazon S3.
/// </summary>
/// <remarks>
/// <para>
/// This is the contract that a storage provider implements. An application works with a container
/// or a blob through <see cref="CloudStorageExtensions.UseContainer"/>, which adds the simpler
/// overloads and checks arguments.
/// </para>
/// <para>
/// A provider applies every condition it is given, and throws <see cref="NotSupportedException"/>
/// for one it cannot apply, including a type of conditions it does not know. It never ignores one. A failure of the service is thrown as the
/// exception type of the provider.
/// </para>
/// </remarks>
public interface ICloudStorageClient {

	/// <summary>
	/// Gets the name of the storage account.
	/// </summary>
	string AccountName { get; }

	/// <summary>
	/// Uses the client of the provider, for what this interface does not offer.
	/// </summary>
	/// <typeparam name="TClient">The type of the client.</typeparam>
	/// <param name="callback">Receives the client.</param>
	/// <exception cref="InvalidOperationException">The provider has no client of this type.</exception>
	Task UsingClientAsync<TClient>(Func<TClient, Task> callback) where TClient : class;

	/// <summary>
	/// Uses the client of the provider, for what this interface does not offer.
	/// </summary>
	/// <typeparam name="TClient">The type of the client.</typeparam>
	/// <typeparam name="TResult">The type of the result.</typeparam>
	/// <param name="callback">Receives the client.</param>
	/// <returns>The result of the callback.</returns>
	/// <exception cref="InvalidOperationException">The provider has no client of this type.</exception>
	Task<TResult> UsingClientAsync<TClient, TResult>(Func<TClient, Task<TResult>> callback) where TClient : class;

	/// <summary>
	/// Creates a container, if it does not exist.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task CreateIfNotExistsAsync(
		string containerId,
		CancellationToken token = default);

	/// <summary>
	/// Deletes a container and every blob in it, if it exists.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task DeleteContainerAsync(
		string containerId,
		CancellationToken token = default);

	/// <summary>
	/// Lists the blobs in a container. Blobs are requested as they are read.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="prefix">Lists only the blobs whose id begins with this value. Lists all of them when not given.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	IAsyncEnumerable<StoredBlob> ListBlobsAsync(
		string containerId,
		string? prefix = null,
		CancellationToken token = default);

	/// <summary>
	/// Uploads a file. An existing blob is replaced, unless the conditions in
	/// <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="sourceFilePath">The full path of the file to upload.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	Task<string?> UploadFileAsync(
		string containerId,
		string blobId,
		string sourceFilePath,
		UploadBlobOptions options,
		CancellationToken token = default);

	/// <summary>
	/// Uploads a string, encoded as UTF-8. An existing blob is replaced, unless the conditions in
	/// <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="content">The content to upload.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	Task<string?> UploadContentAsync(
		string containerId,
		string blobId,
		string content,
		UploadBlobOptions options,
		CancellationToken token = default);

	/// <summary>
	/// Uploads a stream, from its current position. An existing blob is replaced, unless the
	/// conditions in <paramref name="options"/> prevent it.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="stream">The content to upload. It is not closed.</param>
	/// <param name="options">The options for the upload.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	Task<string?> UploadStreamAsync(
		string containerId,
		string blobId,
		Stream stream,
		UploadBlobOptions options,
		CancellationToken token = default);

	/// <summary>
	/// Downloads a blob to a file. An existing file is replaced.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="destinationFilePath">The full path of the file to write.</param>
	/// <param name="options">The options for the download.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task DownloadFileAsync(
		string containerId,
		string blobId,
		string destinationFilePath,
		DownloadBlobOptions? options = null,
		CancellationToken token = default);

	/// <summary>
	/// Downloads a blob to a stream.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="destination">The stream to write to. It is not closed.</param>
	/// <param name="options">The options for the download.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task DownloadStreamAsync(
		string containerId,
		string blobId,
		Stream destination,
		DownloadBlobOptions? options = null,
		CancellationToken token = default);

	/// <summary>
	/// Gets the metadata of a blob.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The metadata, which is empty when the blob has none.</returns>
	Task<IDictionary<string, string>> GetMetaDataAsync(
		string containerId,
		string blobId,
		CancellationToken token = default);

	/// <summary>
	/// Replaces the metadata of a blob.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="metadata">The metadata to set.</param>
	/// <param name="conditions">The conditions for the change.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The version id of the blob, if the container keeps versions; otherwise <see langword="null"/>.</returns>
	/// <remarks>
	/// In a container that keeps versions this creates a new version, and the tags of the blob do
	/// not carry over to it.
	/// </remarks>
	Task<string?> SetMetaDataAsync(
		string containerId,
		string blobId,
		IDictionary<string, string> metadata,
		BlobConditions? conditions = null,
		CancellationToken token = default);

	/// <summary>
	/// Replaces the tags of a blob, where the provider supports them.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="tags">The tags to set.</param>
	/// <param name="conditions">The conditions for the change.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task SetTagsAsync(
		string containerId,
		string blobId,
		IDictionary<string, string> tags,
		BlobConditions? conditions = null,
		CancellationToken token = default);

	/// <summary>
	/// Determines whether a blob exists.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task<bool> ExistsAsync(
		string containerId,
		string blobId,
		CancellationToken token = default);

	/// <summary>
	/// Deletes a blob, if it exists, including its snapshots.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">The id of the blob.</param>
	/// <param name="conditions">The conditions for the deletion.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	Task DeleteBlobAsync(
		string containerId,
		string blobId,
		BlobConditions? conditions = null,
		CancellationToken token = default);

	/// <summary>
	/// Deletes every blob whose id begins with a prefix, including their snapshots.
	/// </summary>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="prefix">The beginning of the id of the blobs to delete.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <exception cref="ArgumentException">
	/// <paramref name="prefix"/> is missing or blank, which would delete every blob in the container.
	/// </exception>
	Task DeleteBlobsAsync(
		string containerId,
		string prefix,
		CancellationToken token = default);

}
