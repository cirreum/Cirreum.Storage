namespace Cirreum.Storage;

/// <summary>
/// Options for uploading a blob.
/// </summary>
/// <remarks>
/// The upload replaces an existing blob, unless <see cref="RequestConditions"/> prevent it.
/// </remarks>
public sealed record UploadBlobOptions {

	/// <summary>
	/// The content type (MIME type) to store with the blob, such as <c>application/pdf</c>. It is
	/// what a browser receives when it opens the blob.
	/// </summary>
	public string? ContentType { get; set; }

	/// <summary>
	/// The metadata to store with the blob.
	/// </summary>
	public IDictionary<string, string>? Metadata { get; set; }

	/// <summary>
	/// The tags to set on the blob, where the provider supports them.
	/// </summary>
	public IDictionary<string, string>? Tags { get; set; }

	/// <summary>
	/// The conditions for the upload.
	/// </summary>
	public RequestBlobConditions? RequestConditions { get; set; }

	/// <summary>
	/// Receives the total number of bytes uploaded so far.
	/// </summary>
	public IProgress<long>? ProgressHandler { get; set; }

	/// <summary>
	/// How the upload is divided into requests.
	/// </summary>
	public TransferOptions TransferOptions { get; set; }

	/// <summary>
	/// How the content is verified. Uses the settings of the provider when not set.
	/// </summary>
	public TransferValidationOptions? TransferValidation { get; set; }

}