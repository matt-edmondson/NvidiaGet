namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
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

		Add(IncludePreReleaseOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		bool includePreRelease = parseResult.GetValue(IncludePreReleaseOption);

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Available Versions");
				System.Console.WriteLine("==========================================");
				System.Console.WriteLine($"Searching for available drivers{(includePreRelease ? " (including pre-release)" : "")}...");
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
					System.Console.WriteLine($"🖥️  Device: {device.DeviceName}");
					System.Console.WriteLine($"   Device Type: {device.DeviceType}");
					System.Console.WriteLine($"   Form Factor: {device.FormFactor}");
					System.Console.WriteLine();
				}

				try
				{
					var availableDrivers = await _driverSearchService.SearchDriversAsync(device, includePreRelease, cancellationToken);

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
							System.Console.WriteLine($"   ✅ Version: {driver.Version}");
							System.Console.WriteLine($"      Release Date: {driver.ReleaseDate:yyyy-MM-dd}");
							System.Console.WriteLine($"      File Size: {driver.FileSizeBytes / (1024 * 1024):F1} MB");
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
}
