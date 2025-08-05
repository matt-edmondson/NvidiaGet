namespace NvidiaGet.Core.Services;
using System.Runtime.InteropServices;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Main service that orchestrates the entire NVIDIA driver management process
/// </summary>
public class NvidiaDriverManager : INvidiaDriverManager
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly IDriverSearchService _driverSearchService;
	private readonly IDriverDownloadService _downloadService;
	private readonly IDriverInstallationService _installationService;

	public NvidiaDriverManager(
		IDeviceDetectionService deviceDetectionService,
		IDriverSearchService driverSearchService,
		IDriverDownloadService downloadService,
		IDriverInstallationService installationService)
	{
		_deviceDetectionService = deviceDetectionService ?? throw new ArgumentNullException(nameof(deviceDetectionService));
		_driverSearchService = driverSearchService ?? throw new ArgumentNullException(nameof(driverSearchService));
		_downloadService = downloadService ?? throw new ArgumentNullException(nameof(downloadService));
		_installationService = installationService ?? throw new ArgumentNullException(nameof(installationService));
	}

	/// <inheritdoc />
	public async Task<IReadOnlyDictionary<GpuDevice, DriverInfo?>> DiscoverLatestDriversAsync(CancellationToken cancellationToken = default)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			Console.WriteLine("NVIDIA driver management is only supported on Windows.");
			return new Dictionary<GpuDevice, DriverInfo?>().AsReadOnly();
		}

		// Step 1: Detect all NVIDIA devices on the system
		var devices = await _deviceDetectionService.DetectDevicesAsync(cancellationToken);

		if (!devices.Any())
		{
			return new Dictionary<GpuDevice, DriverInfo?>().AsReadOnly();
		}

		// Step 2: Find latest drivers for each device
		var results = new Dictionary<GpuDevice, DriverInfo?>();

		foreach (var device in devices)
		{
			cancellationToken.ThrowIfCancellationRequested();

			try
			{
				var latestDriver = await _driverSearchService.FindLatestDriverAsync(device, cancellationToken);
				results[device] = latestDriver;
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				Console.WriteLine($"Failed to find driver for {device.DeviceName}: {ex.Message}");
				results[device] = null;
			}
		}

		return results.AsReadOnly();
	}

	/// <inheritdoc />
	public async Task<IReadOnlyDictionary<GpuDevice, InstallationResult>> UpdateAllDriversAsync(
		IProgress<DownloadProgress>? downloadProgress = null,
		CancellationToken cancellationToken = default)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			var errorResult = new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = "Driver installation is only supported on Windows",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
			Console.WriteLine("NVIDIA driver installation is only supported on Windows.");
			return new Dictionary<GpuDevice, InstallationResult>().AsReadOnly();
		}

		// Step 1: Discover devices and their latest drivers
		var deviceDriverMap = await DiscoverLatestDriversAsync(cancellationToken);

		if (!deviceDriverMap.Any())
		{
			return new Dictionary<GpuDevice, InstallationResult>().AsReadOnly();
		}

		// Step 2: Update drivers for devices that have available updates
		var results = new Dictionary<GpuDevice, InstallationResult>();

		foreach (var (device, driverInfo) in deviceDriverMap)
		{
			cancellationToken.ThrowIfCancellationRequested();

			if (driverInfo == null)
			{
				results[device] = new InstallationResult
				{
					IsSuccess = false,
					ExitCode = -1,
					ErrorMessage = "No driver found for this device",
					RequiresRestart = false,
					InstallationDuration = TimeSpan.Zero
				};
				continue;
			}

			// Check if an update is needed
			if (!IsUpdateNeeded(device, driverInfo))
			{
				results[device] = new InstallationResult
				{
					IsSuccess = true,
					ExitCode = 0,
					ErrorMessage = null,
					RequiresRestart = false,
					InstalledVersion = device.CurrentDriverVersion,
					InstallationDuration = TimeSpan.Zero
				};
				continue;
			}

			try
			{
				var installResult = await UpdateDriverAsync(device, driverInfo, downloadProgress, cancellationToken);
				results[device] = installResult;
			}
			catch (Exception ex) when (ex is not OperationCanceledException)
			{
				Console.WriteLine($"Failed to update driver for {device.DeviceName}: {ex.Message}");
				results[device] = new InstallationResult
				{
					IsSuccess = false,
					ExitCode = -1,
					ErrorMessage = ex.Message,
					RequiresRestart = false,
					InstallationDuration = TimeSpan.Zero
				};
			}
		}

		return results.AsReadOnly();
	}

	/// <inheritdoc />
	public async Task<InstallationResult> UpdateDriverAsync(
		GpuDevice device,
		DriverInfo driverInfo,
		IProgress<DownloadProgress>? downloadProgress = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(device);
		ArgumentNullException.ThrowIfNull(driverInfo);

		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = "Driver installation is only supported on Windows",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}

		var tempDirectory = Path.Combine(Path.GetTempPath(), "NvidiaDriverUpdate");

		try
		{
			// Ensure we have administrator privileges
			if (!_installationService.IsElevated())
			{
				return new InstallationResult
				{
					IsSuccess = false,
					ExitCode = 5,
					ErrorMessage = "Administrator privileges are required for driver installation",
					RequiresRestart = false,
					InstallationDuration = TimeSpan.Zero
				};
			}

			// Step 1: Download the driver
			Console.WriteLine($"Downloading driver {driverInfo.Version} for {device.DeviceName}...");

			var downloadedFilePath = await _downloadService.DownloadDriverAsync(
				driverInfo,
				tempDirectory,
				downloadProgress,
				cancellationToken);

			// Step 2: Verify the download
			Console.WriteLine("Verifying downloaded driver...");

			var isValid = await _downloadService.VerifyDownloadAsync(downloadedFilePath, cancellationToken);
			if (!isValid)
			{
				return new InstallationResult
				{
					IsSuccess = false,
					ExitCode = -1,
					ErrorMessage = "Downloaded driver file failed verification",
					RequiresRestart = false,
					InstallationDuration = TimeSpan.Zero
				};
			}

			// Step 3: Install the driver
			Console.WriteLine($"Installing driver {driverInfo.Version}...");

			var installResult = await _installationService.InstallDriverAsync(
				downloadedFilePath,
				silentInstall: true,
				cancellationToken);

			Console.WriteLine(installResult.IsSuccess
				? $"Driver installation completed successfully. Restart required: {installResult.RequiresRestart}"
				: $"Driver installation failed: {installResult.ErrorMessage}");

			return installResult;
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = $"Driver update failed: {ex.Message}",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}
		finally
		{
			// Clean up temporary files
			await CleanupTempFilesAsync(tempDirectory);
		}
	}

	private static bool IsUpdateNeeded(GpuDevice device, DriverInfo driverInfo)
	{
		// If no current version is detected, assume update is needed
		if (string.IsNullOrEmpty(device.CurrentDriverVersion))
		{
			return true;
		}

		// Simple version comparison - in a real implementation, you'd want more sophisticated version parsing
		try
		{
			var currentVersion = ParseVersion(device.CurrentDriverVersion);
			var availableVersion = ParseVersion(driverInfo.Version);

			return availableVersion > currentVersion;
		}
		catch
		{
			// If version parsing fails, assume update is needed
			return true;
		}
	}

	private static Version ParseVersion(string versionString)
	{
		// Handle NVIDIA version formats like "537.13" or "27.21.14.5368"
		var cleanVersion = versionString.Replace(",", ".").Trim();

		// Try to parse as-is first
		if (Version.TryParse(cleanVersion, out var version))
		{
			return version;
		}

		// Try adding .0 suffixes for short versions
		var parts = cleanVersion.Split('.');
		if (parts.Length == 2 && Version.TryParse($"{cleanVersion}.0.0", out version))
		{
			return version;
		}

		// Fallback to a default version
		return new Version(0, 0, 0, 0);
	}

	private static async Task CleanupTempFilesAsync(string tempDirectory)
	{
		try
		{
			await Task.Run(() =>
			{
				if (Directory.Exists(tempDirectory))
				{
					Directory.Delete(tempDirectory, recursive: true);
				}
			});
		}
		catch
		{
			// Ignore cleanup errors
		}
	}
}
