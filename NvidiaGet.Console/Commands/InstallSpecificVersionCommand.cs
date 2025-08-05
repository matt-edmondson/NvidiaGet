namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;
using System.CommandLine;

/// <summary>
/// Command to install a specific NVIDIA driver version
/// </summary>
public class InstallSpecificVersionCommand : CommandBase
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly IDriverSearchService _driverSearchService;
	private readonly INvidiaDriverManager _driverManager;
	private readonly IDriverInstallationService _installationService;
	private readonly IDriverDownloadService _downloadService;
	private readonly ILogger<InstallSpecificVersionCommand> _logger;

	public Argument<string> VersionArgument { get; private set; } = null!;
	public Option<bool> ForceOption { get; private set; } = null!;
	public Option<bool> SkipElevationCheckOption { get; private set; } = null!;
	public Option<bool> DownloadOnlyOption { get; private set; } = null!;

	public InstallSpecificVersionCommand(
		IDeviceDetectionService deviceDetectionService,
		IDriverSearchService driverSearchService,
		INvidiaDriverManager driverManager,
		IDriverInstallationService installationService,
		IDriverDownloadService downloadService,
		ILogger<InstallSpecificVersionCommand> logger)
		: base("install-version", "Install a specific NVIDIA driver version")
	{
		_deviceDetectionService = deviceDetectionService ?? throw new ArgumentNullException(nameof(deviceDetectionService));
		_driverSearchService = driverSearchService ?? throw new ArgumentNullException(nameof(driverSearchService));
		_driverManager = driverManager ?? throw new ArgumentNullException(nameof(driverManager));
		_installationService = installationService ?? throw new ArgumentNullException(nameof(installationService));
		_downloadService = downloadService ?? throw new ArgumentNullException(nameof(downloadService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific arguments and options
		VersionArgument = new Argument<string>("version")
		{
			Description = "The specific driver version to install (e.g., '537.13')"
		};

		ForceOption = new Option<bool>("--force", "-f")
		{
			Description = "Force installation even if the version is already installed"
		};

		SkipElevationCheckOption = new Option<bool>("--skip-elevation-check")
		{
			Description = "Skip administrator privilege check (not recommended)"
		};

		DownloadOnlyOption = new Option<bool>("--download-only", "-d")
		{
			Description = "Download driver but do not install it"
		};

		Add(VersionArgument);
		Add(ForceOption);
		Add(SkipElevationCheckOption);
		Add(DownloadOnlyOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		string targetVersion = parseResult.GetValue(VersionArgument)!;
		bool force = parseResult.GetValue(ForceOption);
		bool skipElevationCheck = parseResult.GetValue(SkipElevationCheckOption);
		bool downloadOnly = parseResult.GetValue(DownloadOnlyOption);

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Install Specific Version");
				System.Console.WriteLine("================================================");
				System.Console.WriteLine($"{(downloadOnly ? "Downloading" : "Installing")} NVIDIA driver version {targetVersion}...");
				System.Console.WriteLine();
			}

			// Check for admin privileges first (unless we're only downloading)
			if (!downloadOnly)
			{
				if (!skipElevationCheck && !_installationService.IsElevated())
				{
					if (!Silent)
					{
						System.Console.WriteLine("❌ Administrator privileges required for driver installation.");
						System.Console.WriteLine("   Please run this command as Administrator.");
						System.Console.WriteLine();
						System.Console.WriteLine("How to run as Administrator:");
						System.Console.WriteLine("   1. Right-click on Command Prompt or PowerShell");
						System.Console.WriteLine("   2. Select 'Run as administrator'");
						System.Console.WriteLine("   3. Navigate to the application directory");
						System.Console.WriteLine("   4. Run the command again");
						System.Console.WriteLine();
						System.Console.WriteLine("Or use --skip-elevation-check (not recommended)");
						System.Console.WriteLine("Or use --download-only to just download the driver");
					}

					return 1;
				}
			}

			var devices = await _deviceDetectionService.DetectDevicesAsync(cancellationToken);

			if (!devices.Any())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ No NVIDIA devices found on this system.");
					System.Console.WriteLine("   Please ensure:");
					System.Console.WriteLine("   • NVIDIA GPU is properly installed");
					System.Console.WriteLine("   • Device drivers are installed");
					System.Console.WriteLine("   • Device is enabled in Device Manager");
				}

				return 1;
			}

			// Set up progress reporting
			var progress = !Silent ? new Progress<DownloadProgress>(p =>
			{
				var speed = p.BytesPerSecond > 0 ? $" at {p.BytesPerSecond / (1024 * 1024):F1} MB/s" : "";
				var eta = p.EstimatedTimeRemaining.HasValue ? $" ETA: {p.EstimatedTimeRemaining:mm\\:ss}" : "";
				System.Console.Write($"\r⬇️  Downloading: {p.PercentageComplete:F1}% ({p.BytesDownloaded / (1024 * 1024):F1} MB / {p.TotalBytes / (1024 * 1024):F1} MB){speed}{eta}");
			}) : null;

			bool allSuccessful = true;
			var downloadPath = downloadOnly ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "NvidiaDrivers") : null;

			if (downloadOnly && downloadPath != null)
			{
				Directory.CreateDirectory(downloadPath);
				if (!Silent)
				{
					System.Console.WriteLine($"📁 Downloading driver to: {downloadPath}");
					System.Console.WriteLine();
				}
			}

			foreach (var device in devices)
			{
				if (!Silent)
				{
					System.Console.WriteLine($"🖥️  Processing Device: {device.DeviceName}");
				}

				try
				{
					// Search for the specific version
					var availableDrivers = await _driverSearchService.SearchDriversAsync(device, true, cancellationToken);
					var targetDriver = availableDrivers.FirstOrDefault(d =>
						string.Equals(d.Version, targetVersion, StringComparison.OrdinalIgnoreCase));

					if (targetDriver == null)
					{
						if (!Silent)
						{
							System.Console.WriteLine($"   ❌ Driver version {targetVersion} not found for this device.");
							System.Console.WriteLine($"   Available versions:");
							foreach (var driver in availableDrivers.Take(5).OrderByDescending(d => d.ReleaseDate))
							{
								System.Console.WriteLine($"      • {driver.Version} (Released: {driver.ReleaseDate:yyyy-MM-dd})");
							}
						}
						allSuccessful = false;
						continue;
					}

					// Check if already installed (unless force is specified)
					if (!force && !downloadOnly &&
						string.Equals(device.CurrentDriverVersion, targetVersion, StringComparison.OrdinalIgnoreCase))
					{
						if (!Silent)
						{
							System.Console.WriteLine($"   ✅ Driver version {targetVersion} is already installed.");
							System.Console.WriteLine("       Use --force to reinstall.");
						}
						continue;
					}

					if (!Silent)
					{
						System.Console.WriteLine($"   📦 Found driver version {targetDriver.Version}");
						System.Console.WriteLine($"   Release Date: {targetDriver.ReleaseDate:yyyy-MM-dd}");
						System.Console.WriteLine($"   File Size: {targetDriver.FileSizeBytes / (1024 * 1024):F1} MB");
						System.Console.WriteLine();
					}

					if (downloadOnly && downloadPath != null)
					{
						// Download only
						var filePath = Path.Combine(downloadPath, targetDriver.FileName);
						await _downloadService.DownloadDriverAsync(targetDriver, filePath, progress, cancellationToken);

						if (!Silent)
						{
							System.Console.WriteLine();
							System.Console.WriteLine($"   ✅ Downloaded: {filePath}");
						}
					}
					else
					{
						// Full installation
						var result = await _driverManager.UpdateDriverAsync(device, targetDriver, progress, cancellationToken);

						if (!Silent && progress != null)
						{
							System.Console.WriteLine(); // New line after progress
						}

						if (result.IsSuccess)
						{
							if (!Silent)
							{
								System.Console.WriteLine($"   ✅ Successfully installed in {result.InstallationDuration.TotalMinutes:F1} minutes");
								if (result.RequiresRestart)
								{
									System.Console.WriteLine("   🔄 System restart required to complete installation");
								}
							}
						}
						else
						{
							allSuccessful = false;
							if (!Silent)
							{
								System.Console.WriteLine($"   ❌ Installation failed (Exit Code: {result.ExitCode})");
								if (!string.IsNullOrEmpty(result.ErrorMessage))
								{
									System.Console.WriteLine($"   📝 Error: {result.ErrorMessage}");
								}
							}
						}
					}
				}
				catch (Exception ex)
				{
					allSuccessful = false;
					if (!Silent)
					{
						System.Console.WriteLine($"   ❌ Error processing device: {ex.Message}");
					}
				}

				if (!Silent)
				{
					System.Console.WriteLine();
				}
			}

			if (!Silent)
			{
				if (allSuccessful)
				{
					if (downloadOnly)
					{
						System.Console.WriteLine($"🎉 Driver version {targetVersion} downloaded successfully!");
					}
					else
					{
						System.Console.WriteLine($"🎉 Driver version {targetVersion} installed successfully!");
					}
				}
				else
				{
					var operation = downloadOnly ? "download" : "installation";
					System.Console.WriteLine($"⚠️  Some {operation} operations failed. Please check the errors above.");
				}
			}

			return allSuccessful ? 0 : 1;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while installing specific driver version");
			if (!Silent)
			{
				System.Console.WriteLine($"❌ An error occurred: {ex.Message}");
				if (Verbose)
				{
					System.Console.WriteLine($"   Stack trace: {ex.StackTrace}");
				}
			}

			return 1;
		}
	}
}
