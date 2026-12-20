namespace Cirreum.Storage.Tests;

/// <summary>
/// The failure the in-memory storage reports, with the status code a service would use.
/// </summary>
internal sealed class StorageRefusedException(int status, string reason) : Exception($"{status} {reason}") {

	public int Status => status;

}
