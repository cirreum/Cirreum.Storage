namespace Cirreum.Storage;

/// <summary>
/// The algorithm for the checksum that verifies the content of a transfer.
/// </summary>
public enum StorageChecksumAlgorithm {

	/// <summary>
	/// The provider uses the algorithm that suits it. Recommended, and the choice for code that
	/// runs on any provider.
	/// </summary>
	Auto = 0,

	/// <summary>
	/// The transfer asks for no checksum.
	/// </summary>
	None = 1,

	/// <summary>
	/// MD5.
	/// </summary>
	MD5 = 2

}
