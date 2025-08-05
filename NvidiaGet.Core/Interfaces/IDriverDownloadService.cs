namespace NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for downloading NVIDIA drivers
/// </summary>
public interface IDriverDownloadService
{
	/// <summary>
	/// Downloads the specified driver to the given path
	/// </summary>
	/// <param name="driverInfo">Information about the driver to download</param>
	/// <param name="downloadPath">The local path where the driver should be saved</param>
	/// <param name="progress">Progress reporter for download status</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The full path to the downloaded file</returns>
	Task<string> DownloadDriverAsync(
		DriverInfo driverInfo,
		string downloadPath,
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Verifies the integrity of a downloaded driver file
	/// </summary>
	/// <param name="filePath">Path to the downloaded file</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>True if the file is valid, false otherwise</returns>
	Task<bool> VerifyDownloadAsync(string filePath, CancellationToken cancellationToken = default);
}
