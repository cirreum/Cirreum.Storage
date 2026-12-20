namespace Cirreum.Storage;

/// <summary>
/// Options for downloading a blob.
/// </summary>
public sealed record DownloadBlobOptions {

	/// <summary>
	/// The conditions for the download.
	/// </summary>
	public RequestBlobConditions? RequestConditions { get; set; }

	/// <summary>
	/// Receives the total number of bytes downloaded so far.
	/// </summary>
	public IProgress<long>? ProgressHandler { get; set; }

	/// <summary>
	/// How the download is divided into requests.
	/// </summary>
	public TransferOptions TransferOptions { get; set; }

	/// <summary>
	/// How the content is verified. Uses the settings of the provider when not set.
	/// </summary>
	public TransferValidationOptions? TransferValidation { get; set; }

}