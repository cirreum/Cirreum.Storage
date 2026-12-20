namespace Cirreum.Storage;

/// <summary>
/// A blob found in a container.
/// </summary>
public sealed record StoredBlob {

	/// <summary>
	/// The id of the blob.
	/// </summary>
	public required string BlobId { get; init; }

	/// <summary>
	/// The size of the content, in bytes.
	/// </summary>
	public required long Size { get; init; }

	/// <summary>
	/// The content type, when the provider lists it.
	/// </summary>
	public string? ContentType { get; init; }

	/// <summary>
	/// When the blob was last modified, when the provider lists it.
	/// </summary>
	public DateTimeOffset? LastModified { get; init; }

	/// <summary>
	/// The ETag of the blob, when the provider lists it.
	/// </summary>
	public string? Etag { get; init; }

}