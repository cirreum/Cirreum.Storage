namespace Cirreum.Storage;

/// <summary>
/// The entry point for working with a container.
/// </summary>
public static class CloudStorageExtensions {

	/// <summary>
	/// Works with a container. No request is made, and the container does not have to exist.
	/// </summary>
	/// <param name="storage">The storage client.</param>
	/// <param name="containerId">The id of the container.</param>
	/// <returns>A context for the container.</returns>
	/// <exception cref="ArgumentException"><paramref name="containerId"/> is missing or blank.</exception>
	public static CloudStorageContext UseContainer(this ICloudStorageClient storage, string containerId)
		=> new(storage, containerId);

}