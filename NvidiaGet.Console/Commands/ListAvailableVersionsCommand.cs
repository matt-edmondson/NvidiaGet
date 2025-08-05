namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;
using System.CommandLine;

/// <summary>
/// Command to list available NVIDIA driver versions
/// </summary>
public class ListAvailableVersionsCommand : CommandBase
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly IDriverSearchService _driverSearchService;
	private readonly ILogger<ListAvailableVersionsCommand> _logger;

	public Option<bool> IncludePreReleaseOption { get; private set; } = null!;
	public Option<bool> StudioOption { get; private set; } = null!;
	public Option<bool> GameReadyOption { get; private set; } = null!;
	public Option<bool> WorkstationOption { get; private set; } = null!;

	public ListAvailableVersionsCommand(
		IDeviceDetectionService deviceDetectionService,
		IDriverSearchService driverSearchService,
		ILogger<ListAvailableVersionsCommand> logger)
		: base("list-available", "List available NVIDIA driver versions")
	{
		_deviceDetectionService = deviceDetectionService ?? throw new ArgumentNullException(nameof(deviceDetectionService));
		_driverSearchService = driverSearchService ?? throw new ArgumentNullException(nameof(driverSearchService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific options
		IncludePreReleaseOption = new Option<bool>("--include-prerelease", "-p")
		{
			Description = "Include pre-release (beta) drivers in the results"
		};

		// Driver branch options
		StudioOption = new Option<bool>("--studio", "-s")
		{
			Description = "Show only Studio drivers (optimized for content creation)"
		};

		GameReadyOption = new Option<bool>("--game-ready", "-g")
		{
			Description = "Show only Game Ready drivers (optimized for gaming)"
		};

		WorkstationOption = new Option<bool>("--workstation", "-w")
		{
			Description = "Show only Workstation drivers (maximum stability for professional workloads)"
		};

		Add(IncludePreReleaseOption);
		Add(StudioOption);
		Add(GameReadyOption);
		Add(WorkstationOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		bool includePreRelease = parseResult.GetValue(IncludePreReleaseOption);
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
				System.Console.WriteLine("NVIDIA Driver Manager - Available Versions");
				System.Console.WriteLine("==========================================");
				var branchText = requestedBranch != DriverBranch.Unknown ? $" ({requestedBranch.Value.GetDisplayName()})" : "";
				System.Console.WriteLine($"Searching for available drivers{branchText}{(includePreRelease ? " (including pre-release)" : "")}...");
				System.Console.WriteLine();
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

			foreach (var device in devices)
			{
				if (!Silent)
				{
					var recommendedBranch = device.DeviceType.GetRecommendedBranch();
					System.Console.WriteLine($"🖥️  Device: {device.DeviceName}");
					System.Console.WriteLine($"   Device Type: {device.DeviceType}");
					System.Console.WriteLine($"   Form Factor: {device.FormFactor}");
					System.Console.WriteLine($"   Recommended Branch: {recommendedBranch.GetDisplayName()}");
					System.Console.WriteLine();
				}

				try
				{
					var searchBranch = requestedBranch ?? device.DeviceType.GetRecommendedBranch();
				var availableDrivers = await _driverSearchService.SearchDriversAsync(device, includePreRelease, searchBranch, cancellationToken);

					if (!availableDrivers.Any())
					{
						if (!Silent)
						{
							System.Console.WriteLine("   ❌ No compatible drivers found for this device.");
							System.Console.WriteLine();
						}
						continue;
					}

					if (!Silent)
					{
						System.Console.WriteLine($"   📦 Found {availableDrivers.Count} available driver(s):");
						System.Console.WriteLine();

						foreach (var driver in availableDrivers.OrderByDescending(d => d.ReleaseDate))
						{
													System.Console.WriteLine($"   ✅ Version: {driver.GetDisplayString()}");
						System.Console.WriteLine($"      Release Date: {driver.ReleaseDate:yyyy-MM-dd}");
						System.Console.WriteLine($"      File Size: {driver.FileSizeBytes / (1024 * 1024):F1} MB");
						System.Console.WriteLine($"      Branch: {driver.Branch.GetDisplayName()}");
						System.Console.WriteLine($"      WHQL Certified: {(driver.IsWhqlCertified ? "Yes" : "No")}");

							if (Verbose)
							{
								System.Console.WriteLine($"      Download URL: {driver.DownloadUrl}");
								System.Console.WriteLine($"      File Name: {driver.FileName}");
								if (!string.IsNullOrEmpty(driver.ReleaseNotes))
								{
									System.Console.WriteLine($"      Release Notes: {driver.ReleaseNotes}");
								}
							}

							System.Console.WriteLine();
						}
					}
				}
				catch (Exception ex)
				{
					if (!Silent)
					{
						System.Console.WriteLine($"   ❌ Error searching for drivers: {ex.Message}");
						System.Console.WriteLine();
					}
				}
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while listing available driver versions");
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
