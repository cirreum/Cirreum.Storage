namespace Cirreum.Storage;

/// <summary>
/// How the content of a transfer is verified.
/// </summary>
public record TransferValidationOptions {

	/// <summary>
	/// The checksum algorithm to use.
	/// </summary>
	public StorageChecksumAlgorithm ChecksumAlgorithm { get; set; } = StorageChecksumAlgorithm.Auto;

	/// <summary>
	/// Whether a download is checked against its checksum. A
	/// provider that always checks throws <see cref="NotSupportedException"/> when this is
	/// <see langword="false"/>.
	/// </summary>
	public bool AutoValidateChecksum { get; set; } = true;

}