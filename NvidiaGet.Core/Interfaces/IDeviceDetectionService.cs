namespace NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for detecting NVIDIA GPU devices on the system
/// </summary>
public interface IDeviceDetectionService
{
	/// <summary>
	/// Detects all NVIDIA GPU devices on the current system
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>Collection of detected GPU devices</returns>
	Task<IReadOnlyList<GpuDevice>> DetectDevicesAsync(CancellationToken cancellationToken = default);

	/// <summary>
	/// Gets the form factor of the current system (desktop/laptop)
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The detected form factor</returns>
	Task<FormFactor> DetectFormFactorAsync(CancellationToken cancellationToken = default);
}
