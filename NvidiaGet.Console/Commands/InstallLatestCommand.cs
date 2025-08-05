namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;
using System.CommandLine;

/// <summary>
/// Command to install the latest NVIDIA driver version
/// </summary>
public class InstallLatestCommand : CommandBase
{
	private readonly INvidiaDriverManager _driverManager;
	private readonly IDriverInstallationService _installationService;
	private readonly ILogger<InstallLatestCommand> _logger;

	public Option<bool> ForceOption { get; private set; } = null!;
	public Option<bool> SkipElevationCheckOption { get; private set; } = null!;
	public Option<bool> DownloadOnlyOption { get; private set; } = null!;
	public Option<bool> StudioOption { get; private set; } = null!;
	public Option<bool> GameReadyOption { get; private set; } = null!;
	public Option<bool> WorkstationOption { get; private set; } = null!;

	public InstallLatestCommand(
		INvidiaDriverManager driverManager,
		IDriverInstallationService installationService,
		ILogger<InstallLatestCommand> logger)
		: base("install-latest", "Install the latest NVIDIA driver version")
	{
		_driverManager = driverManager ?? throw new ArgumentNullException(nameof(driverManager));
		_installationService = installationService ?? throw new ArgumentNullException(nameof(installationService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific options
		ForceOption = new Option<bool>("--force", "-f")
		{
			Description = "Force installation even if driver is already up to date"
		};

		SkipElevationCheckOption = new Option<bool>("--skip-elevation-check")
		{
			Description = "Skip administrator privilege check (not recommended)"
		};

		DownloadOnlyOption = new Option<bool>("--download-only", "-d")
		{
			Description = "Download drivers but do not install them"
		};

		// Driver branch options
		StudioOption = new Option<bool>("--studio", "-s")
		{
			Description = "Install Studio drivers (optimized for content creation)"
		};

		GameReadyOption = new Option<bool>("--game-ready", "-g")
		{
			Description = "Install Game Ready drivers (optimized for gaming)"
		};

		WorkstationOption = new Option<bool>("--workstation", "-w")
		{
			Description = "Install Workstation drivers (maximum stability for professional workloads)"
		};

		Add(ForceOption);
		Add(SkipElevationCheckOption);
		Add(DownloadOnlyOption);
		Add(StudioOption);
		Add(GameReadyOption);
		Add(WorkstationOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		bool force = parseResult.GetValue(ForceOption);
		bool skipElevationCheck = parseResult.GetValue(SkipElevationCheckOption);
		bool downloadOnly = parseResult.GetValue(DownloadOnlyOption);
		bool studioOnly = parseResult.GetValue(StudioOption);
		bool gameReadyOnly = parseResult.GetValue(GameReadyOption);
		bool workstationOnly = parseResult.GetValue(WorkstationOption);

		// Determine the requested driver branch
		var requestedBranch = GetRequestedBranch(studioOnly, gameReadyOnly, workstationOnly);
		if (requestedBranch == null) return 1; // Invalid combination

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Install Latest");
				System.Console.WriteLine("======================================");
				var branchText = requestedBranch != DriverBranch.Unknown ? $" ({requestedBranch.Value.GetDisplayName()})" : "";
				System.Console.WriteLine(downloadOnly ? $"Downloading latest drivers{branchText}..." : $"Installing latest NVIDIA drivers{branchText}...");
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

			if (downloadOnly)
			{
				// Download only mode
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

				// This functionality exists in UpdateCommand, so we delegate to the driver manager
				var updateResults = await _driverManager.UpdateAllDriversAsync(progress, cancellationToken);
				return ProcessInstallationResults(updateResults, progress, true);
			}
			else
			{
				// Full installation mode
				var updateResults = await _driverManager.UpdateAllDriversAsync(progress, cancellationToken);
				return ProcessInstallationResults(updateResults, progress, false);
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while installing latest drivers");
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

	private int ProcessInstallationResults(IReadOnlyDictionary<GpuDevice, InstallationResult> results, IProgress<DownloadProgress>? progress, bool downloadOnly)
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
					if (downloadOnly)
					{
						System.Console.WriteLine($"   ✅ Successfully downloaded in {result.InstallationDuration.TotalMinutes:F1} minutes");
					}
					else
					{
						System.Console.WriteLine($"   ✅ Successfully installed in {result.InstallationDuration.TotalMinutes:F1} minutes");
						if (result.RequiresRestart)
						{
							System.Console.WriteLine("   🔄 System restart required to complete installation");
						}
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
					var operation = downloadOnly ? "Download" : "Installation";
					System.Console.WriteLine($"   ❌ {operation} failed (Exit Code: {result.ExitCode})");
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
			if (!Silent)
			{
				if (downloadOnly)
				{
					System.Console.WriteLine("🎉 All drivers downloaded successfully!");
				}
				else
				{
					var needsRestart = results.Any(r => r.Value.RequiresRestart);
					System.Console.WriteLine("🎉 All drivers installed successfully!");
					if (needsRestart)
					{
						System.Console.WriteLine("🔄 Please restart your computer to complete the installation.");
					}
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
				var operation = downloadOnly ? "downloads" : "installations";
				System.Console.WriteLine($"⚠️  Some driver {operation} failed. Please check the errors above.");
			}
			return 1;
		}
	}

	/// <summary>
	/// Determines the requested driver branch from command options
	/// </summary>
	private DriverBranch? GetRequestedBranch(bool studioOnly, bool gameReadyOnly, bool workstationOnly)
	{
		var optionCount = (studioOnly ? 1 : 0) + (gameReadyOnly ? 1 : 0) + (workstationOnly ? 1 : 0);

		if (optionCount > 1)
		{
			if (!Silent)
			{
				System.Console.WriteLine("❌ Error: Cannot specify multiple driver branch options simultaneously.");
				System.Console.WriteLine("   Use one of: --studio, --game-ready, or --workstation");
			}
			return null;
		}

		if (studioOnly) return DriverBranch.Studio;
		if (gameReadyOnly) return DriverBranch.GameReady;
		if (workstationOnly) return DriverBranch.Workstation;

		return DriverBranch.Unknown; // Use device-specific default
	}
}
