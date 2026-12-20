namespace Cirreum.Storage.Tests;

/// <summary>
/// What the provider is asked to do for each blob operation.
/// </summary>
public sealed class StorageBlobExtensionsTests {

	private const string File = "File";
	private const string Content = "Content";
	private const string Streamed = "Stream";

	private readonly ICloudStorageClient _client = Substitute.For<ICloudStorageClient>();
	private readonly CancellationToken _token = new CancellationTokenSource().Token;
	private readonly Dictionary<string, string> _values = new() { ["author"] = "Ada" };

	private CloudStorageContext Blob => this._client.UseContainer("invoices").WithBlob("a.pdf");

	private object?[] Sent(string method)
		=> this._client.ReceivedCalls().Single(c => c.GetMethodInfo().Name == method).GetArguments();

	private UploadBlobOptions SentOptions(string source) => (UploadBlobOptions)this.Sent($"Upload{source}Async")[3]!;

	private Task<string?> Upload(string source, CloudStorageContext blob, bool overwrite) => source switch {
		File => blob.UploadFileAsync("c:/a.pdf", overwrite, this._token),
		Content => blob.UploadContentAsync("text", overwrite, this._token),
		_ => blob.UploadStreamAsync(Stream.Null, overwrite, this._token)
	};

	private Task<string?> Upload(string source, CloudStorageContext blob, UploadBlobOptions options) => source switch {
		File => blob.UploadFileAsync("c:/a.pdf", options, this._token),
		Content => blob.UploadContentAsync("text", options, this._token),
		_ => blob.UploadStreamAsync(Stream.Null, options, this._token)
	};

	// ---------------------------------------------------------------------
	// Simple uploads
	// ---------------------------------------------------------------------

	[Theory]
	[InlineData(File)]
	[InlineData(Content)]
	[InlineData(Streamed)]
	public async Task Without_overwrite_the_blob_must_not_exist(string source) {
		await this.Upload(source, this.Blob, overwrite: false);

		this.SentOptions(source).RequestConditions.Should().Be(new BlobConditions { IfNoneMatch = "*" });
	}

	[Theory]
	[InlineData(File)]
	[InlineData(Content)]
	[InlineData(Streamed)]
	public async Task With_overwrite_there_are_no_conditions(string source) {
		await this.Upload(source, this.Blob, overwrite: true);

		this.SentOptions(source).Should().Be(new UploadBlobOptions());
	}

	[Theory]
	[InlineData(File)]
	[InlineData(Content)]
	[InlineData(Streamed)]
	public async Task The_container_the_blob_and_the_token_are_sent(string source) {
		await this.Upload(source, this.Blob, overwrite: true);

		var sent = this.Sent($"Upload{source}Async");
		sent[0].Should().Be("invoices");
		sent[1].Should().Be("a.pdf");
		sent[4].Should().Be(this._token);
	}

	[Fact]
	public async Task The_source_of_each_upload_is_sent() {
		using var stream = new MemoryStream();

		await this.Blob.UploadFileAsync("c:/a.pdf", true);
		await this.Blob.UploadContentAsync("text", true);
		await this.Blob.UploadStreamAsync(stream, true);

		this.Sent("UploadFileAsync")[2].Should().Be("c:/a.pdf");
		this.Sent("UploadContentAsync")[2].Should().Be("text");
		this.Sent("UploadStreamAsync")[2].Should().BeSameAs(stream);
	}

	[Fact]
	public async Task Empty_content_can_be_uploaded() {
		await this.Blob.UploadContentAsync("", true);

		this.Sent("UploadContentAsync")[2].Should().Be("");
	}

	[Theory]
	[InlineData(true, null)]
	[InlineData(false, "*")]
	public async Task A_file_and_its_metadata_are_uploaded_in_one_request(bool overwrite, string? ifNoneMatch) {
		await this.Blob.UploadFileAsync("c:/a.pdf", overwrite, this._values, this._token);

		this._client.ReceivedCalls().Should().ContainSingle();
		var options = this.SentOptions(File);
		options.Metadata.Should().BeSameAs(this._values);
		(options.RequestConditions?.IfNoneMatch).Should().Be(ifNoneMatch);
	}

	[Theory]
	[InlineData(File)]
	[InlineData(Content)]
	[InlineData(Streamed)]
	public async Task The_version_of_the_provider_is_returned(string source) {
		this._client.UploadFileAsync(default!, default!, default!, default!, default).ReturnsForAnyArgs("v2");
		this._client.UploadContentAsync(default!, default!, default!, default!, default).ReturnsForAnyArgs("v2");
		this._client.UploadStreamAsync(default!, default!, default!, default!, default).ReturnsForAnyArgs("v2");

		(await this.Upload(source, this.Blob, overwrite: true)).Should().Be("v2");
	}

	// ---------------------------------------------------------------------
	// Uploads with options
	// ---------------------------------------------------------------------

	private UploadBlobOptions AllOptions() => new() {
		ContentType = "application/pdf",
		Metadata = this._values,
		Tags = new Dictionary<string, string> { ["year"] = "2026" },
		RequestConditions = new() { IfMatch = "\"0x1\"" },
		ProgressHandler = new Progress<long>(),
		TransferOptions = new() { InitialTransferSize = 3L << 30, MaximumTransferSize = 8, MaximumConcurrency = 2 },
		TransferValidation = new() { ChecksumAlgorithm = StorageChecksumAlgorithm.MD5 }
	};

	[Fact]
	public void Every_upload_option_is_covered() {
		// A new option has to be added to the list above, or the tests below would miss it
		var options = this.AllOptions();

		typeof(UploadBlobOptions).GetProperties().Should().OnlyContain(p => p.GetValue(options) != null);
	}

	[Theory]
	[InlineData(File)]
	[InlineData(Content)]
	[InlineData(Streamed)]
	public async Task The_options_are_sent_as_they_are(string source) {
		var options = this.AllOptions();

		await this.Upload(source, this.Blob, options);

		this.SentOptions(source).Should().BeSameAs(options);
	}

	// ---------------------------------------------------------------------
	// Downloads
	// ---------------------------------------------------------------------

	[Fact]
	public async Task DownloadFile_passes_everything() {
		var options = new DownloadBlobOptions();

		await this.Blob.DownloadFileAsync("c:/out.pdf", options, this._token);

		await this._client.Received(1).DownloadFileAsync("invoices", "a.pdf", "c:/out.pdf", options, this._token);
	}

	[Fact]
	public async Task DownloadStream_passes_everything() {
		var options = new DownloadBlobOptions();
		using var destination = new MemoryStream();

		await this.Blob.DownloadStreamAsync(destination, options, this._token);

		await this._client.Received(1).DownloadStreamAsync("invoices", "a.pdf", destination, options, this._token);
	}

	// ---------------------------------------------------------------------
	// Metadata, tags, exists, delete
	// ---------------------------------------------------------------------

	[Fact]
	public async Task GetMetaData_returns_what_the_provider_has() {
		this._client.GetMetaDataAsync("invoices", "a.pdf", this._token).Returns(this._values);

		(await this.Blob.GetMetaDataAsync(this._token)).Should().BeSameAs(this._values);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public async Task Exists_returns_what_the_provider_says(bool exists) {
		this._client.ExistsAsync("invoices", "a.pdf", this._token).Returns(exists);

		(await this.Blob.ExistsAsync(this._token)).Should().Be(exists);
	}

	[Fact]
	public async Task SetMetaData_passes_everything_and_returns_the_version() {
		var conditions = new BlobConditions { IfMatch = "\"0x1\"" };
		this._client.SetMetaDataAsync("invoices", "a.pdf", this._values, conditions, this._token).Returns("v2");

		(await this.Blob.SetMetaDataAsync(this._values, conditions, this._token)).Should().Be("v2");
	}

	[Fact]
	public async Task SetTags_passes_everything() {
		var conditions = new BlobConditions { IfMatch = "\"0x1\"" };

		await this.Blob.SetTagsAsync(this._values, conditions, this._token);

		await this._client.Received(1).SetTagsAsync("invoices", "a.pdf", this._values, conditions, this._token);
	}

	[Fact]
	public async Task Changes_without_conditions_send_none() {
		await this.Blob.SetMetaDataAsync(this._values);
		await this.Blob.SetTagsAsync(this._values);
		await this.Blob.DeleteBlobAsync();

		this.Sent("SetMetaDataAsync")[3].Should().BeNull();
		this.Sent("SetTagsAsync")[3].Should().BeNull();
		this.Sent("DeleteBlobAsync")[2].Should().BeNull();
	}

	[Fact]
	public async Task DeleteBlob_passes_the_token_with_and_without_conditions() {
		var conditions = new BlobConditions { IfMatch = "\"0x1\"" };

		await this.Blob.DeleteBlobAsync(this._token);
		await this.Blob.DeleteBlobAsync(conditions, this._token);

		await this._client.Received(1).DeleteBlobAsync("invoices", "a.pdf", null, this._token);
		await this._client.Received(1).DeleteBlobAsync("invoices", "a.pdf", conditions, this._token);
	}

	[Fact]
	public async Task After_a_deletion_the_container_serves_the_next_blob() {
		var container = this._client.UseContainer("invoices");
		await container.WithBlob("a.pdf").DeleteBlobAsync();

		await container.WithBlob("b.pdf").ExistsAsync();
		await container.WithBlob("a.pdf").UploadContentAsync("again", true);

		await this._client.Received(1).ExistsAsync("invoices", "b.pdf", default);
		this.Sent("UploadContentAsync")[1].Should().Be("a.pdf");
	}

	[Fact]
	public async Task A_blob_that_could_not_be_deleted_can_still_be_used() {
		this._client.DeleteBlobAsync(default!, default!, default, default)
			.ReturnsForAnyArgs(Task.FromException(new IOException("busy")));
		var blob = this.Blob;

		var act = () => blob.DeleteBlobAsync();

		await act.Should().ThrowAsync<IOException>();
		await blob.ExistsAsync();
	}

	[Fact]
	public async Task A_deleted_blob_still_knows_its_id() {
		var blob = this.Blob;

		await blob.DeleteBlobAsync();

		blob.BlobId.Should().Be("a.pdf");
	}

	// ---------------------------------------------------------------------
	// Arguments and failures
	// ---------------------------------------------------------------------

	[Fact]
	public async Task Missing_arguments_are_refused_without_a_request() {
		await Refused("sourceFilePath", () => this.Blob.UploadFileAsync(" ", true));
		await Refused("sourceFilePath", () => this.Blob.UploadFileAsync(null!, new UploadBlobOptions()));
		await Refused("options", () => this.Blob.UploadFileAsync("a", (UploadBlobOptions)null!));
		await Refused("content", () => this.Blob.UploadContentAsync(null!, true));
		await Refused("options", () => this.Blob.UploadContentAsync("a", (UploadBlobOptions)null!));
		await Refused("stream", () => this.Blob.UploadStreamAsync(null!, true));
		await Refused("options", () => this.Blob.UploadStreamAsync(Stream.Null, (UploadBlobOptions)null!));
		await Refused("destinationFilePath", () => this.Blob.DownloadFileAsync(""));
		await Refused("destination", () => this.Blob.DownloadStreamAsync(null!));
		await Refused("metadata", () => this.Blob.SetMetaDataAsync(null!));
		await Refused("tags", () => this.Blob.SetTagsAsync(null!));
		await Refused("conditions", () => this.Blob.DeleteBlobAsync((BlobConditions)null!));
		this._client.ReceivedCalls().Should().BeEmpty();

		static async Task Refused(string parameter, Func<Task> act)
			=> (await act.Should().ThrowAsync<ArgumentException>()).WithParameterName(parameter);
	}

	[Fact]
	public async Task A_failure_of_the_provider_reaches_the_caller_unchanged() {
		var failure = new IOException("offline");
		this._client.UploadContentAsync(default!, default!, default!, default!, default)
			.ReturnsForAnyArgs(Task.FromException<string?>(failure));

		var act = () => this.Blob.UploadContentAsync("x", true);

		(await act.Should().ThrowAsync<IOException>()).Which.Should().BeSameAs(failure);
	}

}
