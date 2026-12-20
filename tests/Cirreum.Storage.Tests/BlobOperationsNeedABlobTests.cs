namespace Cirreum.Storage.Tests;

/// <summary>
/// Every blob operation is refused, without a request, where there is no blob to perform it on.
/// </summary>
public sealed class BlobOperationsNeedABlobTests {

	private static readonly Dictionary<string, string> Values = new() { ["a"] = "1" };

	private static readonly Dictionary<string, Func<CloudStorageContext, Task>> Operations = new() {
		["upload file"] = c => c.UploadFileAsync("a.txt", true),
		["upload file with metadata"] = c => c.UploadFileAsync("a.txt", true, Values),
		["upload file with options"] = c => c.UploadFileAsync("a.txt", new UploadBlobOptions()),
		["upload content"] = c => c.UploadContentAsync("x", true),
		["upload content with options"] = c => c.UploadContentAsync("x", new UploadBlobOptions()),
		["upload stream"] = c => c.UploadStreamAsync(Stream.Null, true),
		["upload stream with options"] = c => c.UploadStreamAsync(Stream.Null, new UploadBlobOptions()),
		["download file"] = c => c.DownloadFileAsync("a.txt"),
		["download stream"] = c => c.DownloadStreamAsync(Stream.Null),
		["get metadata"] = c => c.GetMetaDataAsync(),
		["set metadata"] = c => c.SetMetaDataAsync(Values),
		["set tags"] = c => c.SetTagsAsync(Values),
		["exists"] = c => c.ExistsAsync(),
		["delete"] = c => c.DeleteBlobAsync(),
		["delete with conditions"] = c => c.DeleteBlobAsync(new RequestBlobConditions()),
		["acquire lease"] = c => c.AcquireLeaseAsync(TimeSpan.FromSeconds(15)),
		["renew lease"] = c => c.RenewLeaseAsync(),
		["release lease"] = c => c.ReleaseLeaseAsync(),
		["break lease"] = c => c.BreakLeaseAsync(),
	};

	public static TheoryData<string> Names => [.. Operations.Keys];

	private readonly ICloudStorageClient _client = Substitute.For<ICloudStorageClient>();

	[Fact]
	public void Every_blob_operation_is_covered() {
		// A new operation has to be added to the list above
		var methods = typeof(StorageBlobExtensions).GetMethods()
			.Concat(typeof(StorageLeaseExtensions).GetMethods())
			.Count(m => m.IsStatic && m.IsPublic);

		Operations.Should().HaveCount(methods);
	}

	[Theory]
	[MemberData(nameof(Names))]
	public async Task On_a_container_it_is_refused(string name) {
		var act = () => Operations[name](this._client.UseContainer("invoices"));

		(await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*No blob was chosen*WithBlob*");
		this._client.ReceivedCalls().Should().BeEmpty();
	}

	[Theory]
	[MemberData(nameof(Names))]
	public async Task On_a_deleted_blob_it_is_refused(string name) {
		var blob = this._client.UseContainer("invoices").WithBlob("a.pdf");
		await blob.DeleteBlobAsync();
		this._client.ClearReceivedCalls();

		var act = () => Operations[name](blob);

		(await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*a.pdf*was deleted*");
		this._client.ReceivedCalls().Should().BeEmpty();
	}

	[Theory]
	[MemberData(nameof(Names))]
	public async Task In_a_deleted_container_it_is_refused_also_for_a_blob_taken_before(string name) {
		var container = this._client.UseContainer("invoices");
		var blob = container.WithBlob("a.pdf").WithLease("lease-1");
		await container.DeleteContainerAsync();
		this._client.ClearReceivedCalls();

		var act = () => Operations[name](blob);

		(await act.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*invoices*was deleted*");
		this._client.ReceivedCalls().Should().BeEmpty();
	}

}
