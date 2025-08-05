namespace NvidiaGet.Console;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Configuration;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

class Program
{
	static async Task<int> Main(string[] args)
	{
		System.Console.WriteLine("NVIDIA Driver Manager");
		System.Console.WriteLine("====================");

		// Check if running on Windows
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			System.Console.WriteLine();
			System.Console.WriteLine("❌ Error: This application is only supported on Windows.");
			System.Console.WriteLine("   NVIDIA driver management requires Windows-specific APIs.");
			System.Console.WriteLine();
			System.Console.WriteLine("Supported platforms:");
			System.Console.WriteLine("  • Windows 10 (version 1903 or later)");
			System.Console.WriteLine("  • Windows 11");
			System.Console.WriteLine("  • Windows Server 2019/2022");
			System.Console.WriteLine();
			return 1;
		}

		// Set up dependency injection
		var services = new ServiceCollection();
		services.AddNvidiaDriverServices();
		services.AddConsoleLogging();

		using var serviceProvider = services.BuildServiceProvider();
		var logger = serviceProvider.GetRequiredService<ILogger<Program>>();

		try
		{

			if (args.Length == 0 || args[0] == "detect")
			{
				return await ExecuteDetectCommand(serviceProvider);
			}
			else if (args[0] == "update")
			{
				return await ExecuteUpdateCommand(serviceProvider);
			}
			else if (args[0] == "help" || args[0] == "--help" || args[0] == "-h")
			{
				ShowHelp();
				return 0;
			}
			else
			{
				System.Console.WriteLine($"Unknown command: {args[0]}");
				ShowHelp();
				return 1;
			}
		}
		catch (Exception ex)
		{
			logger.LogError(ex, "An unhandled error occurred");
			System.Console.WriteLine($"Error: {ex.Message}");
			return 1;
		}
	}

	private static void ShowHelp()
	{
		System.Console.WriteLine();
		System.Console.WriteLine("Usage: NvidiaGet [command]");
		System.Console.WriteLine();
		System.Console.WriteLine("Commands:");
		System.Console.WriteLine("  detect    Detect NVIDIA devices and check for available drivers (default)");
		System.Console.WriteLine("  update    Download and install the latest drivers");
		System.Console.WriteLine("  help      Show this help message");
		System.Console.WriteLine();
		System.Console.WriteLine("Examples:");
		System.Console.WriteLine("  NvidiaGet");
		System.Console.WriteLine("  NvidiaGet detect");
		System.Console.WriteLine("  NvidiaGet update");
	}

	private static async Task<int> ExecuteDetectCommand(ServiceProvider serviceProvider)
	{
		var driverManager = serviceProvider.GetRequiredService<INvidiaDriverManager>();

		System.Console.WriteLine("Detecting NVIDIA devices and checking for available drivers...");
		System.Console.WriteLine();

		var deviceDriverMap = await driverManager.DiscoverLatestDriversAsync();

		if (!deviceDriverMap.Any())
		{
			System.Console.WriteLine("No NVIDIA devices found on this system.");
			return 0;
		}

		// Human-readable output
		foreach (var (device, driver) in deviceDriverMap)
		{
			System.Console.WriteLine($"Device: {device.DeviceName}");
			System.Console.WriteLine($"  Type: {device.DeviceType}");
			System.Console.WriteLine($"  Form Factor: {device.FormFactor}");
			System.Console.WriteLine($"  Current Version: {device.CurrentDriverVersion ?? "Unknown"}");

			if (driver != null)
			{
				System.Console.WriteLine($"  Latest Available: {driver.Version}");
				System.Console.WriteLine($"  Release Date: {driver.ReleaseDate:yyyy-MM-dd}");
				System.Console.WriteLine($"  File Size: {driver.FileSizeBytes / (1024 * 1024):N0} MB");
				System.Console.WriteLine($"  WHQL Certified: {driver.IsWhqlCertified}");

				if (!string.IsNullOrEmpty(device.CurrentDriverVersion) &&
					device.CurrentDriverVersion != driver.Version)
				{
					System.Console.WriteLine($"  Status: Update available");
				}
				else
				{
					System.Console.WriteLine($"  Status: Up to date");
				}
			}
			else
			{
				System.Console.WriteLine("  Latest Available: No driver found");
				System.Console.WriteLine("  Status: Unable to check for updates");
			}
			System.Console.WriteLine();
		}

		return 0;
	}

	private static async Task<int> ExecuteUpdateCommand(ServiceProvider serviceProvider)
	{
		var driverManager = serviceProvider.GetRequiredService<INvidiaDriverManager>();

		System.Console.WriteLine("Checking for driver updates...");
		System.Console.WriteLine();

		// Check if running as administrator
		var installationService = serviceProvider.GetRequiredService<IDriverInstallationService>();
		if (!installationService.IsElevated())
		{
			System.Console.WriteLine("Error: Administrator privileges are required for driver installation.");
			System.Console.WriteLine("Please run this command as Administrator.");
			return 1;
		}

		var progress = new Progress<DownloadProgress>(p =>
		{
			System.Console.Write($"\rDownloading: {p.PercentageComplete:F1}% ({p.BytesPerSecond / (1024 * 1024):F1} MB/s)");
			if (p.EstimatedTimeRemaining.HasValue)
			{
				System.Console.Write($" - ETA: {p.EstimatedTimeRemaining.Value:mm\\:ss}");
			}
		});

		var results = await driverManager.UpdateAllDriversAsync(progress);

		System.Console.WriteLine();
		System.Console.WriteLine("Update Results:");
		System.Console.WriteLine("===============");

		var anySuccess = false;
		var anyRequireRestart = false;

		foreach (var (device, result) in results)
		{
			var status = result.IsSuccess ? "✓ Success" : "✗ Failed";
			System.Console.WriteLine($"{device.DeviceName}: {status}");

			if (!result.IsSuccess && !string.IsNullOrEmpty(result.ErrorMessage))
			{
				System.Console.WriteLine($"  Error: {result.ErrorMessage}");
			}
			else if (result.IsSuccess)
			{
				anySuccess = true;
				if (result.RequiresRestart)
				{
					anyRequireRestart = true;
					System.Console.WriteLine("  Restart required");
				}
				if (!string.IsNullOrEmpty(result.InstalledVersion))
				{
					System.Console.WriteLine($"  Installed version: {result.InstalledVersion}");
				}
			}
		}

		System.Console.WriteLine();
		if (anySuccess)
		{
			System.Console.WriteLine("Driver updates completed successfully!");
			if (anyRequireRestart)
			{
				System.Console.WriteLine("Please restart your computer to complete the installation.");
			}
		}
		else
		{
			System.Console.WriteLine("No driver updates were successful.");
		}

		return anySuccess ? 0 : 1;
	}
}
