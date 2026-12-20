namespace Cirreum.Storage;

/// <summary>
/// Operations on a container, and on the blobs in it.
/// </summary>
public static class StorageContainerExtensions {

	/// <summary>
	/// Creates the container, if it does not exist.
	/// </summary>
	/// <param name="context">The container.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static Task CreateIfNotExistsAsync(this CloudStorageContext context, CancellationToken token = default) {
		context.EnsureContainer();
		return context.Storage.CreateIfNotExistsAsync(context.ContainerId, token);
	}

	/// <summary>
	/// Deletes the container and every blob in it, if it exists.
	/// </summary>
	/// <param name="context">The container.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <remarks>
	/// Further operations on this context, and on every context that came from it, throw an
	/// <see cref="InvalidOperationException"/>.
	/// </remarks>
	public static async Task DeleteContainerAsync(this CloudStorageContext context, CancellationToken token = default) {
		context.EnsureContainer();
		await context.Storage.DeleteContainerAsync(context.ContainerId, token);
		context.OnContainerDeleted();
	}

	/// <summary>
	/// Lists the blobs in the container. Blobs are requested as they are read.
	/// </summary>
	/// <param name="context">The container.</param>
	/// <param name="prefix">Lists only the blobs whose id begins with this value. Lists all of them when not given.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	public static IAsyncEnumerable<StoredBlob> ListBlobsAsync(this CloudStorageContext context,
		string? prefix = null,
		CancellationToken token = default) {
		context.EnsureContainer();
		return context.Storage.ListBlobsAsync(context.ContainerId, prefix, token);
	}

	/// <summary>
	/// Deletes every blob whose id begins with a prefix, including their snapshots.
	/// </summary>
	/// <param name="context">The container.</param>
	/// <param name="prefix">The beginning of the id of the blobs to delete.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <exception cref="ArgumentException">
	/// <paramref name="prefix"/> is missing or blank, which would delete every blob in the container.
	/// Use <see cref="DeleteContainerAsync"/> for that.
	/// </exception>
	public static Task DeleteBlobsAsync(this CloudStorageContext context,
		string prefix,
		CancellationToken token = default) {
		ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
		context.EnsureContainer();
		return context.Storage.DeleteBlobsAsync(context.ContainerId, prefix, token);
	}

}