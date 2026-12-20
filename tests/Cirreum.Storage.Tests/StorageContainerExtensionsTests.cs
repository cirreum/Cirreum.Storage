namespace Cirreum.Storage.Tests;

public sealed class StorageContainerExtensionsTests {

	private readonly ICloudStorageClient _client = Substitute.For<ICloudStorageClient>();
	private readonly CancellationToken _token = new CancellationTokenSource().Token;

	[Fact]
	public async Task CreateIfNotExists_passes_the_container_and_the_token() {
		await this._client.UseContainer("invoices").CreateIfNotExistsAsync(this._token);

		await this._client.Received(1).CreateIfNotExistsAsync("invoices", this._token);
	}

	[Fact]
	public async Task DeleteContainer_passes_the_container_and_the_token() {
		await this._client.UseContainer("invoices").DeleteContainerAsync(this._token);

		await this._client.Received(1).DeleteContainerAsync("invoices", this._token);
	}

	[Fact]
	public async Task A_deleted_container_refuses_everything() {
		var container = this._client.UseContainer("invoices");
		await container.DeleteContainerAsync();

		await ShouldBeDeleted(() => container.CreateIfNotExistsAsync());
		await ShouldBeDeleted(() => container.DeleteContainerAsync());
		await ShouldBeDeleted(() => container.DeleteBlobsAsync("2026/"));
		await ShouldBeDeleted(() => {
			container.ListBlobsAsync();
			return Task.CompletedTask;
		});
		await ShouldBeDeleted(() => {
			container.WithBlob("a.pdf");
			return Task.CompletedTask;
		});
		container.ContainerId.Should().Be("invoices");

		static async Task ShouldBeDeleted(Func<Task> act)
			=> (await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*invoices*was deleted*");
	}

	[Fact]
	public async Task Deleting_the_container_through_a_blob_is_known_to_the_container() {
		var container = this._client.UseContainer("invoices");
		await container.WithBlob("a.pdf").DeleteContainerAsync();

		var act = () => container.WithBlob("b.pdf");

		act.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public async Task A_container_that_could_not_be_deleted_can_still_be_used() {
		this._client.DeleteContainerAsync(default!, default).ReturnsForAnyArgs(Task.FromException(new IOException("busy")));
		var container = this._client.UseContainer("invoices");

		var act = () => container.DeleteContainerAsync();

		await act.Should().ThrowAsync<IOException>();
		container.WithBlob("a.pdf").BlobId.Should().Be("a.pdf");
	}

	[Fact]
	public async Task Another_context_for_the_same_container_is_not_affected_by_a_deletion() {
		await this._client.UseContainer("invoices").DeleteContainerAsync();

		await this._client.UseContainer("invoices").CreateIfNotExistsAsync();

		await this._client.Received(1).CreateIfNotExistsAsync("invoices", default);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("2026/")]
	public void ListBlobs_passes_the_prefix_and_the_token(string? prefix) {
		var blobs = Substitute.For<IAsyncEnumerable<StoredBlob>>();
		this._client.ListBlobsAsync("invoices", prefix, this._token).Returns(blobs);

		this._client.UseContainer("invoices").ListBlobsAsync(prefix, this._token).Should().BeSameAs(blobs);
	}

	[Fact]
	public async Task DeleteBlobs_passes_the_prefix_and_the_token() {
		await this._client.UseContainer("invoices").DeleteBlobsAsync("2026/", this._token);

		await this._client.Received(1).DeleteBlobsAsync("invoices", "2026/", this._token);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	[InlineData("\t")]
	public async Task DeleteBlobs_never_deletes_everything(string? prefix) {
		var act = () => this._client.UseContainer("invoices").DeleteBlobsAsync(prefix!);

		(await act.Should().ThrowAsync<ArgumentException>()).WithParameterName("prefix");
		this._client.ReceivedCalls().Should().BeEmpty();
	}

}
