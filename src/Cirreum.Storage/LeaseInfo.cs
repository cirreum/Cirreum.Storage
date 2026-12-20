namespace Cirreum.Storage;

/// <summary>
/// Information related to a lease.
/// </summary>
/// <param name="LeaseId">The id of the lease.</param>
/// <param name="LeaseTime">The approximate time remaining in the lease period, in seconds. This is only provided when breaking a lease.</param>
/// <param name="LastModified">When the blob was last modified.</param>
/// <param name="Etag">The ETag of the blob, to use in the conditions of a later operation.</param>
public record LeaseInfo(string LeaseId, int? LeaseTime, DateTimeOffset LastModified, string Etag);