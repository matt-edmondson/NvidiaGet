namespace NvidiaGet.Console.Commands;
using System.CommandLine;
using System.CommandLine.Parsing;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Command to download and install the latest NVIDIA drivers
/// </summary>
public class UpdateCommand : CommandBase
{
	private readonly INvidiaDriverManager _driverManager;
	private readonly IDriverDownloadService _downloadService;
	private readonly IDriverInstallationService _installationService;
	private readonly ILogger<UpdateCommand> _logger;

	// Public properties to access options from Program.cs
	public Option<bool> ForceOption { get; private set; } = null!;
	public Option<bool> SkipElevationCheckOption { get; private set; } = null!;
	public Option<bool> DownloadOnlyOption { get; private set; } = null!;

	public UpdateCommand(
		INvidiaDriverManager driverManager,
		IDriverDownloadService downloadService,
		IDriverInstallationService installationService,
		ILogger<UpdateCommand> logger)
		: base("update", "Download and install the latest NVIDIA drivers")
	{
		_driverManager = driverManager ?? throw new ArgumentNullException(nameof(driverManager));
		_downloadService = downloadService ?? throw new ArgumentNullException(nameof(downloadService));
		_installationService = installationService ?? throw new ArgumentNullException(nameof(installationService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific options (not global ones)
		SkipElevationCheckOption = new Option<bool>("--skip-elevation-check")
		{
			Description = "Skip administrator privilege check (not recommended)"
		};

		DownloadOnlyOption = new Option<bool>("--download-only", "-d")
		{
			Description = "Download drivers but do not install them"
		};

		Add(SkipElevationCheckOption);
		Add(DownloadOnlyOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		bool force = parseResult.GetValue(ForceOption);
		bool skipElevationCheck = parseResult.GetValue(SkipElevationCheckOption);
		bool downloadOnly = parseResult.GetValue(DownloadOnlyOption);
		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager");
				System.Console.WriteLine("====================");
				System.Console.WriteLine(downloadOnly ? "Downloading drivers..." : "Checking for driver updates...");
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
						System.Console.WriteLine("Or use --download-only to just download drivers");
					}

					return 1;
				}
			}

			// Set up progress reporting
			var progress = !Silent ? new Progress<DownloadProgress>(p =>
			{
				var speed = p.BytesPerSecond > 0 ? $" at {p.BytesPerSecond / (1024 * 1024):F1} MB/s" : "";
				var eta = p.EstimatedTimeRemaining.HasValue ? $" ETA: {p.EstimatedTimeRemaining:mm\\:ss}" : "";
				System.Console.Write($"\r⬇️  Downloading: {p.PercentageComplete:F1}% ({p.BytesDownloaded / (1024 * 1024):F1} MB / {p.TotalBytes / (1024 * 1024):F1} MB){speed}{eta}");
			}) : null;

			// Execute the appropriate operation
			if (downloadOnly)
			{
				var downloadResult = await DownloadDriversOnly(progress, cancellationToken);
				return downloadResult;
			}
			else
			{
				var updateResults = await _driverManager.UpdateAllDriversAsync(progress, cancellationToken);
				return ProcessUpdateResults(updateResults, progress);
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred during driver update");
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

	private async Task<int> DownloadDriversOnly(IProgress<DownloadProgress>? progress, CancellationToken cancellationToken)
	{
		var deviceDriverMap = await _driverManager.DiscoverLatestDriversAsync(cancellationToken);

		if (!deviceDriverMap.Any())
		{
			if (!Silent)
			{
				System.Console.WriteLine("❌ No NVIDIA devices found to download drivers for.");
			}

			return 1;
		}

		var downloadPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "NvidiaDrivers");
		Directory.CreateDirectory(downloadPath);

		if (!Silent)
		{
			System.Console.WriteLine($"📁 Downloading drivers to: {downloadPath}");
			System.Console.WriteLine();
		}

		bool allSuccessful = true;

		foreach (var (device, driverInfo) in deviceDriverMap.Where(kvp => kvp.Value != null))
		{
			try
			{
				if (!Silent)
				{
					System.Console.WriteLine($"📦 Downloading for {device.DeviceName}...");
				}

				var filePath = Path.Combine(downloadPath, driverInfo!.FileName);
				await _downloadService.DownloadDriverAsync(driverInfo, filePath, progress, cancellationToken);

				if (!Silent)
				{
					System.Console.WriteLine($"✅ Downloaded: {filePath}");
					System.Console.WriteLine();
				}
			}
			catch (Exception ex)
			{
				allSuccessful = false;
				if (!Silent)
				{
					System.Console.WriteLine($"❌ Failed to download driver for {device.DeviceName}: {ex.Message}");
					System.Console.WriteLine();
				}
			}
		}

		if (!Silent)
		{
			if (allSuccessful)
			{
				System.Console.WriteLine("🎉 All drivers downloaded successfully!");
				System.Console.WriteLine($"📁 Location: {downloadPath}");
			}
			else
			{
				System.Console.WriteLine("⚠️  Some drivers failed to download. Please check the errors above.");
			}
		}

		return allSuccessful ? 0 : 1;
	}

	private int ProcessUpdateResults(IReadOnlyDictionary<GpuDevice, InstallationResult> results, IProgress<DownloadProgress>? progress)
	{
		if (!Silent && progress != null)
		{
			System.Console.WriteLine(); // New line after progress
			System.Console.WriteLine();
		}

		if (!results.Any())
		{
			if (!Silent)
			{
				System.Console.WriteLine("❌ No NVIDIA devices found to update.");
			}

			return 1;
		}

		bool allSuccessful = true;
		bool hasUpdates = false;

		foreach (var (device, result) in results)
		{
			if (!Silent)
			{
				System.Console.WriteLine($"📦 {device.DeviceName}:");
			}

			if (result.IsSuccess)
			{
				hasUpdates = true;
				if (!Silent)
				{
					System.Console.WriteLine($"   ✅ Successfully installed in {result.InstallationDuration.TotalMinutes:F1} minutes");
					if (result.RequiresRestart)
					{
						System.Console.WriteLine("   🔄 System restart required to complete installation");
					}

					if (Verbose && !string.IsNullOrEmpty(result.ErrorMessage))
					{
						System.Console.WriteLine($"   📝 Additional info: {result.ErrorMessage}");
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

			if (!Silent)
			{
				System.Console.WriteLine();
			}
		}

		if (allSuccessful && hasUpdates)
		{
			var needsRestart = results.Any(r => r.Value.RequiresRestart);
			if (!Silent)
			{
				if (needsRestart)
				{
					System.Console.WriteLine("🎉 All drivers updated successfully!");
					System.Console.WriteLine("🔄 Please restart your computer to complete the installation.");
				}
				else
				{
					System.Console.WriteLine("🎉 All drivers updated successfully!");
				}
			}

			return 0;
		}
		else if (allSuccessful && !hasUpdates)
		{
			if (!Silent)
			{
				System.Console.WriteLine("✅ All drivers are already up to date!");
			}

			return 0;
		}
		else
		{
			if (!Silent)
			{
				System.Console.WriteLine("⚠️  Some driver installations failed. Please check the errors above.");
			}

			return 1;
		}
	}
}
