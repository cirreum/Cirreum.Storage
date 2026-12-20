namespace Cirreum.Storage;

/// <summary>
/// Conditions for an operation that reads or changes a blob, including the lease it is made under.
/// </summary>
public sealed record RequestBlobConditions : BlobConditions {

	/// <summary>
	/// The id of the active lease on the blob. A leased blob can only be changed with it.
	/// </summary>
	public string? LeaseId { get; set; }

	/// <summary>
	/// A SQL expression that the tags of the blob must satisfy, where the provider supports it.
	/// </summary>
	public string? TagConditions { get; set; }

}