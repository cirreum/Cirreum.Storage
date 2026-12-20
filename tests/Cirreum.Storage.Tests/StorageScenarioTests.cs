namespace Cirreum.Storage.Tests;

using System.Text;

/// <summary>
/// Whole pieces of work, against storage that applies every condition and lease.
/// </summary>
public sealed class StorageScenarioTests : IAsyncLifetime {

	private static readonly TimeSpan ThirtySeconds = TimeSpan.FromSeconds(30);

	private DateTimeOffset _now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
	private readonly InMemoryStorageClient _client;
	private readonly CloudStorageContext _container;

	public StorageScenarioTests() {
		this._client = new(() => this._now);
		this._container = this._client.UseContainer("invoices");
	}

	public Task InitializeAsync() => this._container.CreateIfNotExistsAsync();

	public Task DisposeAsync() => Task.CompletedTask;

	private static Dictionary<string, string> Values(string key, string value) => new() { [key] = value };

	private static async Task Refused(int status, Func<Task> act)
		=> (await act.Should().ThrowAsync<StorageRefusedException>()).Which.Status.Should().Be(status);

	private static async Task<string> Read(CloudStorageContext blob, DownloadBlobOptions? options = null) {
		using var stream = new MemoryStream();
		await blob.DownloadStreamAsync(stream, options);
		return Encoding.UTF8.GetString(stream.ToArray());
	}

	private async Task<List<StoredBlob>> List(string? prefix = null) {
		List<StoredBlob> blobs = [];
		await foreach (var blob in this._container.ListBlobsAsync(prefix)) {
			blobs.Add(blob);
		}
		return blobs;
	}

	private async Task Add(params string[] ids) {
		foreach (var id in ids) {
			await this._container.WithBlob(id).UploadContentAsync(id, overwrite: false);
		}
	}

	// ---------------------------------------------------------------------
	// Content
	// ---------------------------------------------------------------------

	[Fact]
	public async Task Content_comes_back_as_it_was_uploaded() {
		var blob = this._container.WithBlob("a.txt");

		await blob.UploadContentAsync("Grüße 👋", overwrite: false);

		(await Read(blob)).Should().Be("Grüße 👋");
	}

	[Fact]
	public async Task A_file_and_a_stream_come_back_as_they_were_uploaded() {
		var source = Path.GetTempFileName();
		var copy = Path.GetTempFileName();
		try {
			await File.WriteAllBytesAsync(source, [1, 2, 3]);
			await this._container.WithBlob("file").UploadFileAsync(source, overwrite: false);
			await this._container.WithBlob("stream").UploadStreamAsync(new MemoryStream([4, 5]), overwrite: false);

			await this._container.WithBlob("file").DownloadFileAsync(copy);
			(await File.ReadAllBytesAsync(copy)).Should().Equal(1, 2, 3);
			await this._container.WithBlob("stream").DownloadFileAsync(copy);
			(await File.ReadAllBytesAsync(copy)).Should().Equal(4, 5);
		} finally {
			File.Delete(source);
			File.Delete(copy);
		}
	}

	[Fact]
	public async Task Overwrite_decides_whether_an_existing_blob_is_replaced() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);

		await Refused(409, () => blob.UploadContentAsync("two", overwrite: false));
		(await Read(blob)).Should().Be("one");

		await blob.UploadContentAsync("two", overwrite: true);
		(await Read(blob)).Should().Be("two");
	}

	[Fact]
	public async Task A_refused_upload_does_not_touch_the_metadata() {
		var source = Path.GetTempFileName();
		try {
			var blob = this._container.WithBlob("a.txt");
			await blob.UploadFileAsync(source, false, Values("by", "Ada"));

			await Refused(409, () => blob.UploadFileAsync(source, false, Values("by", "Bob")));

			(await blob.GetMetaDataAsync()).Should().Contain("by", "Ada");
		} finally {
			File.Delete(source);
		}
	}

	[Fact]
	public async Task Two_writers_with_the_same_etag_cannot_both_win() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);
		var etag = (await this.List()).Single().Etag;
		UploadBlobOptions IfUnchanged() => new() { RequestConditions = new() { IfMatch = etag } };

		await blob.UploadContentAsync("first", IfUnchanged());

		await Refused(412, () => blob.UploadContentAsync("second", IfUnchanged()));
		(await Read(blob)).Should().Be("first");
	}

	[Fact]
	public async Task A_tag_condition_decides_whether_a_change_happens() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("draft", new UploadBlobOptions { Tags = Values("state", "draft") });
		var onlyFinal = new RequestBlobConditions { TagConditions = "\"state\" = 'final'" };

		await Refused(412, () => blob.DeleteBlobAsync(onlyFinal));
		await blob.SetTagsAsync(Values("state", "final"));
		await blob.DeleteBlobAsync(onlyFinal);

		(await this._container.WithBlob("a.txt").ExistsAsync()).Should().BeFalse();
	}

	// ---------------------------------------------------------------------
	// Containers
	// ---------------------------------------------------------------------

	[Fact]
	public async Task The_list_shows_what_is_in_the_container() {
		await this._container.WithBlob("2026/a.pdf").UploadContentAsync("abc", new UploadBlobOptions { ContentType = "application/pdf" });
		await this._container.WithBlob("2025/b.txt").UploadContentAsync("", overwrite: false);

		(await this.List()).Select(b => b.BlobId).Should().Equal("2025/b.txt", "2026/a.pdf");
		var blob = (await this.List("2026/")).Should().ContainSingle().Subject;
		blob.Size.Should().Be(3);
		blob.ContentType.Should().Be("application/pdf");
		blob.LastModified.Should().Be(this._now);
		(await this.List("2024/")).Should().BeEmpty();
	}

	[Fact]
	public async Task Every_blob_in_a_list_can_be_worked_on() {
		await this.Add("a", "b", "c");

		foreach (var found in await this.List()) {
			var blob = this._container.WithBlob(found.BlobId);
			(await Read(blob)).Should().Be(found.BlobId);
			await blob.DeleteBlobAsync();
		}

		(await this.List()).Should().BeEmpty();
	}

	[Fact]
	public async Task Deleting_by_prefix_leaves_the_rest() {
		await this.Add("2025/a", "2026/a", "2026/b", "20260/a");

		await this._container.DeleteBlobsAsync("2026/");

		(await this.List()).Select(b => b.BlobId).Should().Equal("2025/a", "20260/a");
	}

	[Fact]
	public async Task Deleting_what_is_not_there_is_not_a_failure() {
		var blob = () => this._container.WithBlob("missing").DeleteBlobAsync();
		var container = () => this._client.UseContainer("missing").DeleteContainerAsync();

		await blob.Should().NotThrowAsync();
		await container.Should().NotThrowAsync();
	}

	// ---------------------------------------------------------------------
	// Leases
	// ---------------------------------------------------------------------

	private async Task<CloudStorageContext> LeasedBlob(TimeSpan? duration = null) {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);
		await blob.AcquireLeaseAsync(duration ?? ThirtySeconds);
		return blob;
	}

	[Fact]
	public async Task Only_the_holder_can_change_a_leased_blob() {
		var holder = await this.LeasedBlob();
		var other = this._container.WithBlob("a.txt");

		await Refused(412, () => other.UploadContentAsync("stolen", overwrite: true));
		await Refused(412, () => other.SetMetaDataAsync(Values("by", "Bob")));
		await Refused(412, () => other.SetTagsAsync(Values("by", "Bob")));
		await Refused(412, () => other.DeleteBlobAsync());
		(await Read(other)).Should().Be("one");

		await holder.UploadContentAsync("two", overwrite: true);
		await holder.SetMetaDataAsync(Values("by", "Ada"));
		await holder.SetTagsAsync(Values("by", "Ada"));
		(await Read(holder)).Should().Be("two");
		await holder.DeleteBlobAsync();
		(await other.ExistsAsync()).Should().BeFalse();
	}

	[Fact]
	public async Task Only_one_can_acquire_the_lease() {
		await this.LeasedBlob();

		await Refused(409, () => this._container.WithBlob("a.txt").AcquireLeaseAsync(ThirtySeconds));
	}

	[Fact]
	public async Task A_released_lease_is_free_for_the_next() {
		var first = await this.LeasedBlob();
		await first.ReleaseLeaseAsync();

		var second = this._container.WithBlob("a.txt");
		await second.AcquireLeaseAsync(ThirtySeconds);

		await second.UploadContentAsync("second", overwrite: true);
		await Refused(412, () => first.UploadContentAsync("first", overwrite: true));
	}

	[Fact]
	public async Task After_a_release_the_same_context_can_change_the_blob_again() {
		var blob = await this.LeasedBlob();
		await blob.ReleaseLeaseAsync();

		await blob.UploadContentAsync("two", overwrite: true);

		(await Read(blob)).Should().Be("two");
	}

	[Fact]
	public async Task Renewing_keeps_the_lease_beyond_its_first_duration() {
		var holder = await this.LeasedBlob();
		for (var i = 0; i < 4; i++) {
			this._now += TimeSpan.FromSeconds(20);
			await holder.RenewLeaseAsync();
		}

		await Refused(409, () => this._container.WithBlob("a.txt").AcquireLeaseAsync(ThirtySeconds));
		await holder.UploadContentAsync("still mine", overwrite: true);
	}

	[Fact]
	public async Task A_holder_whose_lease_expired_cannot_overwrite_the_next_one() {
		var first = await this.LeasedBlob();
		this._now += TimeSpan.FromSeconds(31);
		var second = this._container.WithBlob("a.txt");
		await second.AcquireLeaseAsync(ThirtySeconds);

		await Refused(412, () => first.UploadContentAsync("late", overwrite: true));
		await Refused(409, () => first.RenewLeaseAsync());
		await Refused(409, () => first.ReleaseLeaseAsync());
		(await Read(second)).Should().Be("one");
	}

	[Fact]
	public async Task A_change_under_an_expired_lease_is_refused_rather_than_made_without_one() {
		var holder = await this.LeasedBlob();
		this._now += TimeSpan.FromSeconds(31);

		await Refused(412, () => holder.UploadContentAsync("late", overwrite: true));

		(await Read(holder)).Should().Be("one");
	}

	[Fact]
	public async Task A_lease_can_be_handed_to_another_process() {
		var holder = await this.LeasedBlob();

		var worker = this._client.UseContainer("invoices").WithBlob("a.txt").WithLease(holder.LeaseId!);

		await worker.UploadContentAsync("by the worker", overwrite: true);
		await worker.ReleaseLeaseAsync();
		(await Read(holder)).Should().Be("by the worker");
	}

	[Fact]
	public async Task A_lease_without_an_end_lasts_until_it_is_broken() {
		var holder = await this.LeasedBlob(Timeout.InfiniteTimeSpan);
		this._now += TimeSpan.FromDays(365);
		await holder.UploadContentAsync("a year later", overwrite: true);

		var next = this._container.WithBlob("a.txt");
		await next.BreakLeaseAsync(TimeSpan.Zero);
		await next.AcquireLeaseAsync(ThirtySeconds);

		await Refused(412, () => holder.UploadContentAsync("late", overwrite: true));
	}

	[Fact]
	public async Task A_holder_can_finish_its_work_while_its_lease_is_breaking() {
		var holder = await this.LeasedBlob();

		(await holder.BreakLeaseAsync(TimeSpan.FromSeconds(10))).LeaseTime.Should().Be(10);
		await holder.UploadContentAsync("finishing", overwrite: true);

		this._now += TimeSpan.FromSeconds(11);
		await Refused(412, () => holder.UploadContentAsync("late", overwrite: true));
	}

	[Fact]
	public async Task The_etag_of_a_lease_can_be_used_as_a_condition() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);
		var lease = await blob.AcquireLeaseAsync(ThirtySeconds);
		var unchanged = new RequestBlobConditions { IfMatch = lease.Etag };

		await blob.UploadContentAsync("two", new UploadBlobOptions { RequestConditions = unchanged });

		await Refused(412, () => blob.SetMetaDataAsync(Values("by", "Ada"), unchanged));
	}

}
