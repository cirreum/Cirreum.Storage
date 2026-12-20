namespace Cirreum.Storage.Tests;

using System.Runtime.CompilerServices;
using System.Text;

/// <summary>
/// Storage that holds to the contract: every condition is applied, and a leased blob is changed
/// only under its lease.
/// </summary>
internal sealed class InMemoryStorageClient(Func<DateTimeOffset> clock) : ICloudStorageClient {

	private sealed class Stored {
		public byte[] Content = [];
		public string? ContentType;
		public Dictionary<string, string> Metadata = [];
		public Dictionary<string, string> Tags = [];
		public int Version;
		public DateTimeOffset Modified;
		public string? LeaseId;
		public TimeSpan LeaseDuration;
		public DateTimeOffset LeaseEnds;
		public string Etag => $"\"0x{this.Version}\"";
	}

	private readonly Dictionary<string, SortedDictionary<string, Stored>> _containers = [];
	private int _version;
	private int _leases;

	public string AccountName => "memory";

	public Task UsingClientAsync<TClient>(Func<TClient, Task> callback) where TClient : class
		=> throw new InvalidOperationException();

	public Task<TResult> UsingClientAsync<TClient, TResult>(Func<TClient, Task<TResult>> callback) where TClient : class
		=> throw new InvalidOperationException();

	public async Task CreateIfNotExistsAsync(string containerId, CancellationToken token = default) {
		await Task.Yield();
		this._containers.TryAdd(containerId, new(StringComparer.Ordinal));
	}

	public async Task DeleteContainerAsync(string containerId, CancellationToken token = default) {
		await Task.Yield();
		this._containers.Remove(containerId);
	}

	public async IAsyncEnumerable<StoredBlob> ListBlobsAsync(string containerId, string? prefix = null,
		[EnumeratorCancellation] CancellationToken token = default) {
		var found = this.Container(containerId).Where(b => b.Key.StartsWith(prefix ?? "", StringComparison.Ordinal));
		foreach (var (id, blob) in found.ToArray()) {
			token.ThrowIfCancellationRequested();
			await Task.Yield();
			yield return new() {
				BlobId = id,
				Size = blob.Content.Length,
				ContentType = blob.ContentType,
				LastModified = blob.Modified,
				Etag = blob.Etag
			};
		}
	}

	public async Task<string?> UploadFileAsync(string containerId, string blobId, string sourceFilePath,
		UploadBlobOptions options, CancellationToken token = default)
		=> this.Upload(containerId, blobId, await File.ReadAllBytesAsync(sourceFilePath, token), options);

	public async Task<string?> UploadContentAsync(string containerId, string blobId, string content,
		UploadBlobOptions options, CancellationToken token = default) {
		await Task.Yield();
		return this.Upload(containerId, blobId, Encoding.UTF8.GetBytes(content), options);
	}

	public async Task<string?> UploadStreamAsync(string containerId, string blobId, Stream stream,
		UploadBlobOptions options, CancellationToken token = default) {
		using var copy = new MemoryStream();
		await stream.CopyToAsync(copy, token);
		return this.Upload(containerId, blobId, copy.ToArray(), options);
	}

	private string Upload(string containerId, string blobId, byte[] content, UploadBlobOptions options) {
		var container = this.Container(containerId);
		container.TryGetValue(blobId, out var blob);
		this.Check(blob, options.RequestConditions, change: true);
		if (blob is null) {
			container[blobId] = blob = new();
		}
		blob.Content = content;
		blob.ContentType = options.ContentType;
		blob.Metadata = new(options.Metadata ?? new Dictionary<string, string>());
		blob.Tags = new(options.Tags ?? new Dictionary<string, string>());
		options.ProgressHandler?.Report(content.Length);
		return this.Changed(blob);
	}

	public async Task DownloadFileAsync(string containerId, string blobId, string destinationFilePath,
		DownloadBlobOptions? options = null, CancellationToken token = default) {
		await using var file = File.Create(destinationFilePath);
		await this.DownloadStreamAsync(containerId, blobId, file, options, token);
	}

	public async Task DownloadStreamAsync(string containerId, string blobId, Stream destination,
		DownloadBlobOptions? options = null, CancellationToken token = default) {
		var blob = this.Blob(containerId, blobId);
		this.Check(blob, options?.RequestConditions, change: false);
		await destination.WriteAsync(blob.Content, token);
		options?.ProgressHandler?.Report(blob.Content.Length);
	}

	public async Task<IDictionary<string, string>> GetMetaDataAsync(string containerId, string blobId,
		CancellationToken token = default) {
		await Task.Yield();
		return new Dictionary<string, string>(this.Blob(containerId, blobId).Metadata);
	}

	public async Task<string?> SetMetaDataAsync(string containerId, string blobId, IDictionary<string, string> metadata,
		RequestBlobConditions? conditions = null, CancellationToken token = default) {
		await Task.Yield();
		var blob = this.Blob(containerId, blobId);
		this.Check(blob, conditions, change: true);
		blob.Metadata = new(metadata);
		return this.Changed(blob);
	}

	public async Task SetTagsAsync(string containerId, string blobId, IDictionary<string, string> tags,
		RequestBlobConditions? conditions = null, CancellationToken token = default) {
		await Task.Yield();
		var blob = this.Blob(containerId, blobId);
		this.Check(blob, conditions, change: true);
		blob.Tags = new(tags);
	}

	public async Task<bool> ExistsAsync(string containerId, string blobId, CancellationToken token = default) {
		await Task.Yield();
		return this._containers.TryGetValue(containerId, out var container) && container.ContainsKey(blobId);
	}

	public async Task DeleteBlobAsync(string containerId, string blobId, RequestBlobConditions? conditions = null,
		CancellationToken token = default) {
		await Task.Yield();
		var container = this.Container(containerId);
		if (container.TryGetValue(blobId, out var blob)) {
			this.Check(blob, conditions, change: true);
			container.Remove(blobId);
		}
	}

	public async Task DeleteBlobsAsync(string containerId, string prefix, CancellationToken token = default) {
		ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
		await foreach (var blob in this.ListBlobsAsync(containerId, prefix, token)) {
			await this.DeleteBlobAsync(containerId, blob.BlobId, null, token);
		}
	}

	public async Task<LeaseInfo> AcquireLeaseAsync(string containerId, string blobId, TimeSpan duration,
		BlobConditions? conditions = null, CancellationToken token = default) {
		await Task.Yield();
		var blob = this.Blob(containerId, blobId);
		if (this.IsLeased(blob)) {
			throw new StorageRefusedException(409, "LeaseAlreadyPresent");
		}
		CheckState(blob, conditions);
		blob.LeaseId = $"lease-{++this._leases}";
		blob.LeaseDuration = duration;
		this.StartLease(blob);
		return Info(blob, blob.LeaseId, null);
	}

	public async Task<LeaseInfo> RenewLeaseAsync(string containerId, string blobId, string leaseId,
		BlobConditions? conditions = null, CancellationToken token = default) {
		await Task.Yield();
		var blob = this.HeldBy(containerId, blobId, leaseId);
		CheckState(blob, conditions);
		this.StartLease(blob);
		return Info(blob, leaseId, null);
	}

	public async Task<LeaseInfo> ReleaseLeaseAsync(string containerId, string blobId, string leaseId,
		CancellationToken token = default) {
		await Task.Yield();
		var blob = this.HeldBy(containerId, blobId, leaseId);
		blob.LeaseId = null;
		return Info(blob, leaseId, null);
	}

	public async Task<LeaseInfo> BreakLeaseAsync(string containerId, string blobId, TimeSpan? breakPeriod = null,
		BlobConditions? conditions = null, CancellationToken token = default) {
		await Task.Yield();
		var blob = this.Blob(containerId, blobId);
		CheckState(blob, conditions);
		if (blob.LeaseId is null) {
			throw new StorageRefusedException(409, "LeaseNotPresentWithLeaseOperation");
		}
		if (breakPeriod is { } period && clock() + period < blob.LeaseEnds) {
			blob.LeaseEnds = clock() + period;
		}
		return Info(blob, "", Math.Max(0, (int)(blob.LeaseEnds - clock()).TotalSeconds));
	}

	private SortedDictionary<string, Stored> Container(string containerId)
		=> this._containers.TryGetValue(containerId, out var container)
			? container
			: throw new StorageRefusedException(404, "ContainerNotFound");

	private Stored Blob(string containerId, string blobId)
		=> this.Container(containerId).TryGetValue(blobId, out var blob)
			? blob
			: throw new StorageRefusedException(404, "BlobNotFound");

	private Stored HeldBy(string containerId, string blobId, string leaseId) {
		var blob = this.Blob(containerId, blobId);
		return blob.LeaseId == leaseId
			? blob
			: throw new StorageRefusedException(409, "LeaseIdMismatchWithLeaseOperation");
	}

	private void StartLease(Stored blob)
		=> blob.LeaseEnds = blob.LeaseDuration == Timeout.InfiniteTimeSpan
			? DateTimeOffset.MaxValue
			: clock() + blob.LeaseDuration;

	private bool IsLeased(Stored blob) => blob.LeaseId is not null && blob.LeaseEnds > clock();

	private void Check(Stored? blob, RequestBlobConditions? conditions, bool change) {
		CheckState(blob, conditions);
		var leased = blob is not null && this.IsLeased(blob);
		if (conditions?.LeaseId is { } leaseId) {
			if (!leased) {
				throw new StorageRefusedException(412, "LeaseNotPresentWithBlobOperation");
			}
			if (blob!.LeaseId != leaseId) {
				throw new StorageRefusedException(412, "LeaseIdMismatchWithBlobOperation");
			}
		} else if (leased && change) {
			throw new StorageRefusedException(412, "LeaseIdMissing");
		}
		if (conditions?.TagConditions is { } condition
			&& !(blob?.Tags.Any(t => $"\"{t.Key}\" = '{t.Value}'" == condition) ?? false)) {
			throw new StorageRefusedException(412, "ConditionNotMet");
		}
	}

	private static void CheckState(Stored? blob, BlobConditions? conditions) {
		if (conditions is null) {
			return;
		}
		if (conditions.IfNoneMatch == "*" && blob is not null) {
			throw new StorageRefusedException(409, "BlobAlreadyExists");
		}
		if ((conditions.IfMatch is { } match && blob?.Etag != match)
			|| (conditions.IfNoneMatch is { } none && blob?.Etag == none)
			|| (conditions.IfModifiedSince is { } since && blob?.Modified <= since)
			|| (conditions.IfUnmodifiedSince is { } until && blob?.Modified > until)) {
			throw new StorageRefusedException(412, "ConditionNotMet");
		}
	}

	private string Changed(Stored blob) {
		blob.Version = ++this._version;
		blob.Modified = clock();
		return $"v{blob.Version}";
	}

	private static LeaseInfo Info(Stored blob, string leaseId, int? time) => new(leaseId, time, blob.Modified, blob.Etag);

}
