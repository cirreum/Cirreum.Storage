namespace Cirreum.Storage;

/// <summary>
/// Operations on the lease of a blob, where the provider supports leases.
/// </summary>
public static class StorageLeaseExtensions {

	/// <summary>
	/// Acquires a lease on the blob. The context holds the lease from then on: it makes its
	/// requests under it, and can renew and release it.
	/// </summary>
	/// <param name="context">The blob, which must exist.</param>
	/// <param name="duration">
	/// How long the lease lasts, or <see cref="Timeout.InfiniteTimeSpan"/> for one that does not
	/// expire. The provider sets the limits: Azure accepts 15 to 60 seconds.
	/// </param>
	/// <param name="conditions">The conditions for acquiring the lease.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The <see cref="LeaseInfo"/>.</returns>
	public static async Task<LeaseInfo> AcquireLeaseAsync(this CloudStorageContext context,
		TimeSpan duration,
		BlobConditions? conditions = null,
		CancellationToken token = default) {
		var blobId = context.EnsureBlob();
		var lease = await context.Storage.AcquireLeaseAsync(context.ContainerId, blobId, duration, conditions, token);
		context.OnLeaseChanged(lease.LeaseId);
		return lease;
	}

	/// <summary>
	/// Renews the lease this context holds, for the duration it was acquired with.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="conditions">The conditions for renewing the lease.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The <see cref="LeaseInfo"/>.</returns>
	/// <exception cref="InvalidOperationException">The context holds no lease.</exception>
	public static async Task<LeaseInfo> RenewLeaseAsync(this CloudStorageContext context,
		BlobConditions? conditions = null,
		CancellationToken token = default) {
		var leaseId = context.EnsureLease();
		var lease = await context.Storage.RenewLeaseAsync(context.ContainerId, context.BlobId!, leaseId, conditions, token);
		context.OnLeaseChanged(lease.LeaseId);
		return lease;
	}

	/// <summary>
	/// Releases the lease this context holds, so that others can acquire one at once.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The <see cref="LeaseInfo"/>.</returns>
	/// <exception cref="InvalidOperationException">The context holds no lease.</exception>
	public static async Task<LeaseInfo> ReleaseLeaseAsync(this CloudStorageContext context,
		CancellationToken token = default) {
		var leaseId = context.EnsureLease();
		var lease = await context.Storage.ReleaseLeaseAsync(context.ContainerId, context.BlobId!, leaseId, token);
		context.OnLeaseChanged(null);
		return lease;
	}

	/// <summary>
	/// Ends the lease on the blob, whoever holds it.
	/// </summary>
	/// <param name="context">The blob.</param>
	/// <param name="breakPeriod">
	/// How long the lease continues before it ends. <see cref="TimeSpan.Zero"/> ends it at once, and
	/// <see langword="null"/> lets the time that remains run out.
	/// </param>
	/// <param name="conditions">The conditions for breaking the lease.</param>
	/// <param name="token">The token to cancel the operation with.</param>
	/// <returns>The <see cref="LeaseInfo"/>, with the seconds that remain.</returns>
	public static async Task<LeaseInfo> BreakLeaseAsync(this CloudStorageContext context,
		TimeSpan? breakPeriod = null,
		BlobConditions? conditions = null,
		CancellationToken token = default) {
		var blobId = context.EnsureBlob();
		var lease = await context.Storage.BreakLeaseAsync(context.ContainerId, blobId, breakPeriod, conditions, token);
		if (lease.LeaseTime is null or 0) {
			// While time remains the holder can still work under the lease, so it is kept
			context.OnLeaseChanged(null);
		}
		return lease;
	}

}