namespace Cirreum.Storage;

/// <summary>
/// A container, or a blob within it, to perform operations on.
/// </summary>
/// <remarks>
/// <para>
/// A container context can be kept and used for any number of blobs, also at the same time.
/// <see cref="WithBlob"/> returns a new context for each of them.
/// </para>
/// <para>
/// A blob context remembers the lease it holds and makes its requests under that lease. Contexts
/// for the same blob do not share a lease.
/// </para>
/// </remarks>
public sealed class CloudStorageContext {

	// Shared by every context that came from the same container, so that deleting the container
	// is known to all of them.
	private sealed class ContainerState {
		public volatile bool Deleted;
	}

	private readonly ContainerState _container;
	private volatile bool _blobDeleted;
	private volatile string? _leaseId;

	/// <summary>
	/// Initializes a new instance of the <see cref="CloudStorageContext"/> class.
	/// </summary>
	/// <param name="storage">The storage client to use.</param>
	/// <param name="containerId">The id of the container.</param>
	/// <param name="blobId">Optional. The id of a blob within the container.</param>
	/// <exception cref="ArgumentException">An id is blank.</exception>
	public CloudStorageContext(ICloudStorageClient storage, string containerId, string? blobId = null)
		: this(storage, containerId, blobId, new()) {
	}

	private CloudStorageContext(ICloudStorageClient storage, string containerId, string? blobId, ContainerState container) {
		ArgumentNullException.ThrowIfNull(storage);
		ArgumentException.ThrowIfNullOrWhiteSpace(containerId);
		if (blobId is not null) {
			ArgumentException.ThrowIfNullOrWhiteSpace(blobId);
		}
		this.Storage = storage;
		this.ContainerId = containerId;
		this.BlobId = blobId;
		this._container = container;
	}

	/// <summary>
	/// Gets the id of the container.
	/// </summary>
	public string ContainerId { get; }

	/// <summary>
	/// Gets the id of the blob, or <see langword="null"/> for a container context.
	/// </summary>
	public string? BlobId { get; }

	/// <summary>
	/// Gets the id of the lease this context holds on the blob, if any.
	/// </summary>
	public string? LeaseId => this._leaseId;

	/// <summary>
	/// Works with a blob in this container. No request is made, and the blob does not have to exist.
	/// </summary>
	/// <param name="blobId">The id of the blob.</param>
	/// <returns>A new context for the blob. This context does not change.</returns>
	/// <exception cref="ArgumentException"><paramref name="blobId"/> is missing or blank.</exception>
	/// <exception cref="InvalidOperationException">The container was deleted through this context.</exception>
	public CloudStorageContext WithBlob(string blobId) {
		ArgumentException.ThrowIfNullOrWhiteSpace(blobId);
		this.EnsureContainer();
		return new(this.Storage, this.ContainerId, blobId, this._container);
	}

	/// <summary>
	/// Works with the blob under a lease that was acquired elsewhere. No request is made.
	/// </summary>
	/// <param name="leaseId">The id of the lease.</param>
	/// <returns>A new context for the same blob that holds the lease. This context does not change.</returns>
	/// <exception cref="ArgumentException"><paramref name="leaseId"/> is missing or blank.</exception>
	/// <exception cref="InvalidOperationException">This is not a blob context, or the blob was deleted through it.</exception>
	public CloudStorageContext WithLease(string leaseId) {
		ArgumentException.ThrowIfNullOrWhiteSpace(leaseId);
		this.EnsureBlob();
		return new(this.Storage, this.ContainerId, this.BlobId, this._container) { _leaseId = leaseId };
	}

	internal ICloudStorageClient Storage { get; }

	internal void EnsureContainer() {
		if (this._container.Deleted) {
			throw new InvalidOperationException($"The container '{this.ContainerId}' was deleted.");
		}
	}

	internal string EnsureBlob() {
		this.EnsureContainer();
		if (this.BlobId is null) {
			throw new InvalidOperationException($"No blob was chosen in the container '{this.ContainerId}'. Call {nameof(WithBlob)} first.");
		}
		if (this._blobDeleted) {
			throw new InvalidOperationException($"The blob '{this.BlobId}' was deleted. Call {nameof(WithBlob)} again to create a new one with the same id.");
		}
		return this.BlobId;
	}

	internal string EnsureLease() {
		this.EnsureBlob();
		return this._leaseId
			?? throw new InvalidOperationException($"This context holds no lease on the blob '{this.BlobId}'. Acquire one, or call {nameof(WithLease)}.");
	}

	internal void OnContainerDeleted() => this._container.Deleted = true;

	internal void OnBlobDeleted() {
		this._blobDeleted = true;
		this._leaseId = null;
	}

	internal void OnLeaseChanged(string? leaseId) => this._leaseId = leaseId;

	/// <summary>
	/// Adds the lease this context holds, unless the caller named one. The caller's own object is
	/// left as it was.
	/// </summary>
	internal RequestBlobConditions? UnderLease(RequestBlobConditions? conditions) {
		var leaseId = this._leaseId;
		if (leaseId is null || !string.IsNullOrWhiteSpace(conditions?.LeaseId)) {
			return conditions;
		}
		return (conditions ?? new()) with { LeaseId = leaseId };
	}

}