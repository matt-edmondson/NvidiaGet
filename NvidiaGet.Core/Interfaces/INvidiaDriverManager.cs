namespace NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Main service that orchestrates the entire NVIDIA driver management process
/// </summary>
public interface INvidiaDriverManager
{
	/// <summary>
	/// Detects NVIDIA devices and finds the latest available drivers
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Dictionary mapping devices to their latest drivers</returns>
	Task<IReadOnlyDictionary<GpuDevice, DriverInfo?>> DiscoverLatestDriversAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Downloads and installs the latest driver for all supported devices
	/// </summary>
	/// <param name="downloadProgress">Progress reporter for download operations</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Results of the installation for each device</returns>
	Task<IReadOnlyDictionary<GpuDevice, InstallationResult>> UpdateAllDriversAsync(
		IProgress<DownloadProgress>? downloadProgress = null,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Downloads and installs the driver for a specific device
	/// </summary>
	/// <param name="device">The device to update</param>
	/// <param name="driverInfo">The driver to install</param>
	/// <param name="downloadProgress">Progress reporter for download operations</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Result of the installation</returns>
	Task<InstallationResult> UpdateDriverAsync(
		GpuDevice device,
		DriverInfo driverInfo,
		IProgress<DownloadProgress>? downloadProgress = null,
		CancellationToken cancellationToken = default);
}
