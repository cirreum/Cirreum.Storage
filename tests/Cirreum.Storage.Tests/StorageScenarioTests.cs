namespace Cirreum.Storage.Tests;

using System.Text;

/// <summary>
/// Whole pieces of work, against storage that applies every condition.
/// </summary>
public sealed class StorageScenarioTests : IAsyncLifetime {

	private readonly DateTimeOffset _now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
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
	// Conditions
	// ---------------------------------------------------------------------

	[Fact]
	public async Task A_blob_that_changed_is_not_deleted_or_given_other_metadata() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);
		var seen = new BlobConditions { IfMatch = (await this.List()).Single().Etag };
		await blob.UploadContentAsync("two", overwrite: true);

		await Refused(412, () => blob.SetMetaDataAsync(Values("by", "Ada"), seen));
		await Refused(412, () => blob.SetTagsAsync(Values("by", "Ada"), seen));
		await Refused(412, () => blob.DeleteBlobAsync(seen));

		(await Read(blob)).Should().Be("two");
	}

	[Fact]
	public async Task A_blob_that_did_not_change_is_not_downloaded_again() {
		var blob = this._container.WithBlob("a.txt");
		await blob.UploadContentAsync("one", overwrite: false);
		var etag = (await this.List()).Single().Etag;

		await Refused(412, () => Read(blob, new DownloadBlobOptions { RequestConditions = new() { IfNoneMatch = etag } }));
	}

	[Fact]
	public async Task A_provider_refuses_conditions_it_does_not_know() {
		var blob = this._container.WithBlob("a.txt");
		var foreign = new OtherProviderConditions { Region = "north" };

		var act = () => blob.UploadContentAsync("one", new UploadBlobOptions { RequestConditions = foreign });

		await act.Should().ThrowAsync<NotSupportedException>();
		(await blob.ExistsAsync()).Should().BeFalse();
	}

	private sealed record OtherProviderConditions : BlobConditions {
		public string? Region { get; init; }
	}

}
