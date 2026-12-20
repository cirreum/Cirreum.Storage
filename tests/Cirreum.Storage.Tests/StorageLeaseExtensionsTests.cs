namespace Cirreum.Storage.Tests;

/// <summary>
/// A context holds the lease it acquired for as long as the lease can be used.
/// </summary>
public sealed class StorageLeaseExtensionsTests {

	private static readonly TimeSpan Duration = TimeSpan.FromSeconds(30);

	private readonly ICloudStorageClient _client = Substitute.For<ICloudStorageClient>();
	private readonly CancellationToken _token = new CancellationTokenSource().Token;
	private readonly BlobConditions _conditions = new() { IfMatch = "\"0x1\"" };

	private CloudStorageContext Blob => this._client.UseContainer("invoices").WithBlob("a.pdf");

	private static LeaseInfo Lease(string id, int? time = null) => new(id, time, DateTimeOffset.UnixEpoch, "\"0x2\"");

	private static Task<LeaseInfo> Failure => Task.FromException<LeaseInfo>(new IOException());

	private static async Task Fails<TException>(Func<Task> act) where TException : Exception
		=> await act.Should().ThrowAsync<TException>();

	[Fact]
	public async Task Acquire_passes_everything_and_the_context_holds_the_lease() {
		var lease = Lease("lease-1");
		this._client.AcquireLeaseAsync("invoices", "a.pdf", Duration, this._conditions, this._token).Returns(lease);
		var blob = this.Blob;

		(await blob.AcquireLeaseAsync(Duration, this._conditions, this._token)).Should().BeSameAs(lease);

		blob.LeaseId.Should().Be("lease-1");
	}

	[Fact]
	public async Task A_lease_that_was_not_acquired_is_not_held() {
		this._client.AcquireLeaseAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Failure);
		var blob = this.Blob;

		await Fails<IOException>(() => blob.AcquireLeaseAsync(Duration));

		blob.LeaseId.Should().BeNull();
	}

	[Fact]
	public async Task A_failed_acquire_keeps_the_lease_already_held() {
		this._client.AcquireLeaseAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Failure);
		var blob = this.Blob.WithLease("lease-1");

		await Fails<IOException>(() => blob.AcquireLeaseAsync(Duration));

		blob.LeaseId.Should().Be("lease-1");
	}

	[Fact]
	public async Task An_expired_lease_can_be_followed_by_a_new_one_on_the_same_context() {
		this._client.AcquireLeaseAsync(default!, default!, default, default, default)
			.ReturnsForAnyArgs(Lease("lease-1"), Lease("lease-2"));
		var blob = this.Blob;

		await blob.AcquireLeaseAsync(Duration);
		await blob.AcquireLeaseAsync(Duration);

		blob.LeaseId.Should().Be("lease-2");
	}

	[Fact]
	public async Task Renew_sends_the_id_of_the_lease_held() {
		var lease = Lease("lease-1");
		this._client.RenewLeaseAsync("invoices", "a.pdf", "lease-1", this._conditions, this._token).Returns(lease);
		var blob = this.Blob.WithLease("lease-1");

		(await blob.RenewLeaseAsync(this._conditions, this._token)).Should().BeSameAs(lease);

		blob.LeaseId.Should().Be("lease-1");
	}

	[Fact]
	public async Task A_failed_renewal_keeps_the_lease_so_it_can_be_tried_again() {
		this._client.RenewLeaseAsync(default!, default!, default!, default, default).ReturnsForAnyArgs(Failure);
		var blob = this.Blob.WithLease("lease-1");

		await Fails<IOException>(() => blob.RenewLeaseAsync());

		blob.LeaseId.Should().Be("lease-1");
	}

	[Fact]
	public async Task Release_sends_the_id_of_the_lease_held_and_the_context_lets_go_of_it() {
		var lease = Lease("lease-1");
		this._client.ReleaseLeaseAsync("invoices", "a.pdf", "lease-1", this._token).Returns(lease);
		var blob = this.Blob.WithLease("lease-1");

		(await blob.ReleaseLeaseAsync(this._token)).Should().BeSameAs(lease);

		blob.LeaseId.Should().BeNull();
	}

	[Fact]
	public async Task A_failed_release_keeps_the_lease_so_it_can_be_tried_again() {
		this._client.ReleaseLeaseAsync(default!, default!, default!, default).ReturnsForAnyArgs(Failure);
		var blob = this.Blob.WithLease("lease-1");

		await Fails<IOException>(() => blob.ReleaseLeaseAsync());

		blob.LeaseId.Should().Be("lease-1");
	}

	[Fact]
	public async Task Renewing_or_releasing_without_a_lease_is_refused_without_a_request() {
		var renew = () => this.Blob.RenewLeaseAsync();
		var release = () => this.Blob.ReleaseLeaseAsync();

		(await renew.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*no lease*a.pdf*WithLease*");
		(await release.Should().ThrowAsync<InvalidOperationException>()).WithMessage("*no lease*a.pdf*WithLease*");
		this._client.ReceivedCalls().Should().BeEmpty();
	}

	[Fact]
	public async Task A_released_lease_cannot_be_released_again() {
		this._client.ReleaseLeaseAsync(default!, default!, default!, default).ReturnsForAnyArgs(Lease("lease-1"));
		var blob = this.Blob.WithLease("lease-1");
		await blob.ReleaseLeaseAsync();

		await Fails<InvalidOperationException>(() => blob.ReleaseLeaseAsync());
	}

	[Fact]
	public async Task Break_passes_everything_and_needs_no_lease() {
		var lease = Lease("", 0);
		this._client.BreakLeaseAsync("invoices", "a.pdf", TimeSpan.Zero, this._conditions, this._token).Returns(lease);

		(await this.Blob.BreakLeaseAsync(TimeSpan.Zero, this._conditions, this._token)).Should().BeSameAs(lease);
	}

	[Theory]
	[InlineData(null, null)]
	[InlineData(0, null)]
	[InlineData(1, "lease-1")]
	[InlineData(20, "lease-1")]
	public async Task A_broken_lease_is_held_while_time_remains(int? secondsLeft, string? held) {
		this._client.BreakLeaseAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Lease("", secondsLeft));
		var blob = this.Blob.WithLease("lease-1");

		await blob.BreakLeaseAsync();

		blob.LeaseId.Should().Be(held);
	}

	[Fact]
	public async Task A_lease_belongs_to_one_context_only() {
		this._client.AcquireLeaseAsync(default!, default!, default, default, default).ReturnsForAnyArgs(Lease("lease-1"));
		var container = this._client.UseContainer("invoices");
		var holder = container.WithBlob("a.pdf");
		var other = container.WithBlob("a.pdf");

		await holder.AcquireLeaseAsync(Duration);

		holder.LeaseId.Should().Be("lease-1");
		other.LeaseId.Should().BeNull();
		container.LeaseId.Should().BeNull();
	}

}
