namespace NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for installing NVIDIA drivers
/// </summary>
public interface IDriverInstallationService
{
	/// <summary>
	/// Installs the driver from the specified file path
	/// </summary>
	/// <param name="driverFilePath">Path to the driver installer file</param>
	/// <param name="silentInstall">Whether to perform a silent installation</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The result of the installation</returns>
	Task<InstallationResult> InstallDriverAsync(
		string driverFilePath,
		bool silentInstall = true,
		CancellationToken cancellationToken = default);

	/// <summary>
	/// Checks if administrator privileges are available for installation
	/// </summary>
	/// <returns>True if running with administrator privileges</returns>
	bool IsElevated();

	/// <summary>
	/// Uninstalls the current NVIDIA driver
	/// </summary>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The result of the uninstallation</returns>
	Task<InstallationResult> UninstallCurrentDriverAsync(CancellationToken cancellationToken = default);
}
