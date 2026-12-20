namespace Cirreum.Storage;

/// <summary>
/// How a transfer is divided into requests. The provider decides what is not set.
/// </summary>
public record struct TransferOptions {

	/// <summary>
	/// The size of the first request, in bytes. A blob no larger than this is transferred in a
	/// single request.
	/// </summary>
	public long? InitialTransferSize { get; set; }

	/// <summary>
	/// The largest size of each request after the first, in bytes.
	/// </summary>
	public long? MaximumTransferSize { get; set; }

	/// <summary>
	/// The largest number of requests made at the same time.
	/// </summary>
	public int? MaximumConcurrency { get; set; }

}