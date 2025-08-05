namespace NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for searching and retrieving NVIDIA driver information
/// </summary>
public interface IDriverSearchService
{
	/// <summary>
	/// Finds the latest available driver for the specified device
	/// </summary>
	/// <param name="device">The GPU device to find drivers for</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The latest driver information, or null if no driver is found</returns>
	Task<DriverInfo?> FindLatestDriverAsync(GpuDevice device, CancellationToken cancellationToken = default);

	/// <summary>
	/// Searches for available drivers for the specified device
	/// </summary>
	/// <param name="device">The GPU device to search drivers for</param>
	/// <param name="includePreRelease">Whether to include pre-release drivers</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Collection of available drivers</returns>
	Task<IReadOnlyList<DriverInfo>> SearchDriversAsync(
		GpuDevice device,
		bool includePreRelease = false,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Finds the latest available driver for the specified device and driver branch
	/// </summary>
	/// <param name="device">The GPU device to find drivers for</param>
	/// <param name="branch">The driver branch (Game Ready, Studio, or Workstation)</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The latest driver information, or null if no driver is found</returns>
	Task<DriverInfo?> FindLatestDriverAsync(GpuDevice device, DriverBranch branch, CancellationToken cancellationToken = default);

	/// <summary>
	/// Searches for available drivers for the specified device with driver branch selection
	/// </summary>
	/// <param name="device">The GPU device to search drivers for</param>
	/// <param name="includePreRelease">Whether to include pre-release drivers</param>
	/// <param name="branch">The driver branch (Game Ready, Studio, or Workstation)</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Collection of available drivers</returns>
	Task<IReadOnlyList<DriverInfo>> SearchDriversAsync(
		GpuDevice device,
		bool includePreRelease = false,
		DriverBranch branch = DriverBranch.Unknown,
		CancellationToken cancellationToken = default);
}
