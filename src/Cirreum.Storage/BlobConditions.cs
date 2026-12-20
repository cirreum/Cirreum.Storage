namespace Cirreum.Storage;

/// <summary>
/// Conditions that must hold for an operation on a blob to go ahead.
/// </summary>
/// <remarks>
/// The ETag conditions are the ones to rely on. The provider throws <see cref="NotSupportedException"/>
/// for a condition it cannot apply.
/// </remarks>
public record BlobConditions {

	/// <summary>
	/// Only when the blob has been modified since this point in time.
	/// </summary>
	public DateTimeOffset? IfModifiedSince { get; set; }

	/// <summary>
	/// Only when the blob has not been modified since this point in time.
	/// </summary>
	public DateTimeOffset? IfUnmodifiedSince { get; set; }

	/// <summary>
	/// Only when the blob has this ETag.
	/// </summary>
	public string? IfMatch { get; set; }

	/// <summary>
	/// Only when the blob does not have this ETag. Use <c>*</c> for an operation that must not
	/// find a blob at all.
	/// </summary>
	public string? IfNoneMatch { get; set; }

}