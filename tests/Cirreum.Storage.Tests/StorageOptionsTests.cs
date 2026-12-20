namespace Cirreum.Storage.Tests;

public sealed class StorageOptionsTests {

	[Fact]
	public void Upload_options_start_empty() {
		var options = new UploadBlobOptions();

		options.ContentType.Should().BeNull();
		options.Metadata.Should().BeNull();
		options.Tags.Should().BeNull();
		options.RequestConditions.Should().BeNull();
		options.ProgressHandler.Should().BeNull();
		options.TransferValidation.Should().BeNull();
		options.TransferOptions.Should().Be(default(TransferOptions));
	}

	[Fact]
	public void Download_options_start_empty() {
		var options = new DownloadBlobOptions();

		options.RequestConditions.Should().BeNull();
		options.ProgressHandler.Should().BeNull();
		options.TransferValidation.Should().BeNull();
		options.TransferOptions.Should().Be(default(TransferOptions));
	}

	[Fact]
	public void Content_is_verified_by_default() {
		var options = new TransferValidationOptions();

		options.ChecksumAlgorithm.Should().Be(StorageChecksumAlgorithm.Auto);
		options.AutoValidateChecksum.Should().BeTrue();
	}

	[Fact]
	public void Transfer_sizes_above_2_GB_are_kept() {
		var options = new TransferOptions { InitialTransferSize = 5L << 30, MaximumTransferSize = 4L << 30 };

		options.InitialTransferSize.Should().Be(5_368_709_120);
		options.MaximumTransferSize.Should().Be(4_294_967_296);
	}

	[Fact]
	public void Transfer_options_compare_by_value() {
		var options = new TransferOptions { InitialTransferSize = 1, MaximumTransferSize = 2, MaximumConcurrency = 3 };

		options.Should().Be(new TransferOptions { InitialTransferSize = 1, MaximumTransferSize = 2, MaximumConcurrency = 3 });
		options.Should().NotBe(options with { InitialTransferSize = 9 });
		options.Should().NotBe(options with { MaximumTransferSize = 9 });
		options.Should().NotBe(options with { MaximumConcurrency = 9 });
	}

	[Fact]
	public void Conditions_compare_by_value() {
		var now = DateTimeOffset.UtcNow;
		BlobConditions Conditions() => new() { IfMatch = "a", IfNoneMatch = "b", IfModifiedSince = now, IfUnmodifiedSince = now };

		Conditions().Should().Be(Conditions());
		Conditions().Should().NotBe(Conditions() with { IfMatch = null });
		Conditions().Should().NotBe(Conditions() with { IfNoneMatch = null });
		Conditions().Should().NotBe(Conditions() with { IfModifiedSince = null });
		Conditions().Should().NotBe(Conditions() with { IfUnmodifiedSince = null });
	}

}
