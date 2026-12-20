namespace Cirreum.Storage.Tests;

/// <summary>
/// A context never changes which container or blob it stands for, so it can be kept and shared.
/// </summary>
public sealed class CloudStorageContextTests {

	private readonly ICloudStorageClient _client = Substitute.For<ICloudStorageClient>();

	[Fact]
	public void UseContainer_makes_a_container_context_without_a_request() {
		var container = this._client.UseContainer("invoices");

		container.ContainerId.Should().Be("invoices");
		container.BlobId.Should().BeNull();
		container.LeaseId.Should().BeNull();
		this._client.ReceivedCalls().Should().BeEmpty();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	public void A_container_id_is_required(string? containerId) {
		var act = () => this._client.UseContainer(containerId!);

		act.Should().Throw<ArgumentException>().WithParameterName("containerId");
	}

	[Fact]
	public void A_client_is_required() {
		var act = () => new CloudStorageContext(null!, "invoices");

		act.Should().Throw<ArgumentNullException>().WithParameterName("storage");
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	public void A_blob_id_is_required(string? blobId) {
		var act = () => this._client.UseContainer("invoices").WithBlob(blobId!);

		act.Should().Throw<ArgumentException>().WithParameterName("blobId");
	}

	[Fact]
	public void The_constructor_accepts_no_blob_but_not_a_blank_one() {
		new CloudStorageContext(this._client, "invoices").BlobId.Should().BeNull();
		new CloudStorageContext(this._client, "invoices", "a.pdf").BlobId.Should().Be("a.pdf");

		var act = () => new CloudStorageContext(this._client, "invoices", " ");
		act.Should().Throw<ArgumentException>().WithParameterName("blobId");
	}

	[Fact]
	public void WithBlob_returns_a_new_context_and_leaves_the_container_as_it_was() {
		var container = this._client.UseContainer("invoices");

		var first = container.WithBlob("a.pdf");
		var second = container.WithBlob("b.pdf");

		first.Should().NotBeSameAs(container).And.NotBeSameAs(second);
		first.BlobId.Should().Be("a.pdf");
		second.BlobId.Should().Be("b.pdf");
		second.ContainerId.Should().Be("invoices");
		container.BlobId.Should().BeNull();
	}

	[Fact]
	public void WithBlob_on_a_blob_gives_another_blob_in_the_same_container() {
		var first = this._client.UseContainer("invoices").WithBlob("a.pdf");

		var second = first.WithBlob("b.pdf");

		second.BlobId.Should().Be("b.pdf");
		second.ContainerId.Should().Be("invoices");
		first.BlobId.Should().Be("a.pdf");
	}

	[Fact]
	public async Task One_container_serves_many_blobs_at_the_same_time() {
		this._client.ExistsAsync(default!, default!, default).ReturnsForAnyArgs(Task.FromResult(true));
		var container = this._client.UseContainer("invoices");
		string[] ids = [.. Enumerable.Range(0, 200).Select(i => $"{i}.pdf")];

		await Parallel.ForEachAsync(ids, async (id, token) => await container.WithBlob(id).ExistsAsync(token));

		this._client.ReceivedCalls().Select(c => (string)c.GetArguments()[1]!).Should().BeEquivalentTo(ids);
	}

	[Fact]
	public void WithLease_returns_a_new_context_that_holds_the_lease() {
		var blob = this._client.UseContainer("invoices").WithBlob("a.pdf");

		var leased = blob.WithLease("lease-1");

		leased.LeaseId.Should().Be("lease-1");
		leased.BlobId.Should().Be("a.pdf");
		leased.ContainerId.Should().Be("invoices");
		blob.LeaseId.Should().BeNull();
		this._client.ReceivedCalls().Should().BeEmpty();
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	[InlineData("  ")]
	public void A_lease_id_is_required(string? leaseId) {
		var act = () => this._client.UseContainer("invoices").WithBlob("a.pdf").WithLease(leaseId!);

		act.Should().Throw<ArgumentException>().WithParameterName("leaseId");
	}

	[Fact]
	public void A_container_cannot_hold_a_lease() {
		var act = () => this._client.UseContainer("invoices").WithLease("lease-1");

		act.Should().Throw<InvalidOperationException>().WithMessage("*No blob was chosen*invoices*");
	}

	[Fact]
	public void The_next_blob_does_not_take_the_lease_along() {
		var leased = this._client.UseContainer("invoices").WithBlob("a.pdf").WithLease("lease-1");

		leased.WithBlob("b.pdf").LeaseId.Should().BeNull();
	}

}
