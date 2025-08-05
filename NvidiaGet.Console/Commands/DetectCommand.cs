namespace NvidiaGet.Console.Commands;
using System.CommandLine;
using System.CommandLine.Parsing;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;

/// <summary>
/// Command to detect NVIDIA devices and check for available driver updates
/// </summary>
public class DetectCommand : Command
{
	private readonly INvidiaDriverManager _driverManager;
	private readonly ILogger<DetectCommand> _logger;

	public DetectCommand(INvidiaDriverManager driverManager, ILogger<DetectCommand> logger)
		: base("detect", "Detect NVIDIA devices and check for available driver updates")
	{
		_driverManager = driverManager ?? throw new ArgumentNullException(nameof(driverManager));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Action will be set by Program.cs with access to global options
	}

	public async Task<int> ExecuteAsync(bool verbose = false, bool silent = false, CancellationToken cancellationToken = default)
	{
		try
		{
			if (!silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager");
				System.Console.WriteLine("====================");
				System.Console.WriteLine("Detecting NVIDIA devices and checking for available drivers...");
				System.Console.WriteLine();
			}

			var deviceDriverMap = await _driverManager.DiscoverLatestDriversAsync(cancellationToken);

			if (!deviceDriverMap.Any())
			{
				if (!silent)
				{
					System.Console.WriteLine("❌ No NVIDIA devices found on this system.");
					System.Console.WriteLine("   Please ensure:");
					System.Console.WriteLine("   • NVIDIA GPU is properly installed");
					System.Console.WriteLine("   • Device drivers are installed");
					System.Console.WriteLine("   • Device is enabled in Device Manager");
				}
				return 1;
			}

			var hasUpdates = false;

			foreach (var (device, driverInfo) in deviceDriverMap)
			{
				if (!silent)
				{
					System.Console.WriteLine($"🔍 Found Device: {device.DeviceName}");
					System.Console.WriteLine($"   Device Type: {device.DeviceType}");
					System.Console.WriteLine($"   Form Factor: {device.FormFactor}");
					System.Console.WriteLine($"   Current Driver: {device.CurrentDriverVersion ?? "Unknown"}");

					if (verbose)
					{
						System.Console.WriteLine($"   Device ID: {device.DeviceId}");
						System.Console.WriteLine($"   Supported: {device.IsSupported}");
					}
				}

				if (driverInfo != null)
				{
					if (!silent)
					{
						System.Console.WriteLine($"   ✅ Latest Driver: {driverInfo.Version}");
						System.Console.WriteLine($"   Release Date: {driverInfo.ReleaseDate:yyyy-MM-dd}");
						System.Console.WriteLine($"   Download Size: {driverInfo.FileSizeBytes / (1024 * 1024):F1} MB");
						System.Console.WriteLine($"   WHQL Certified: {(driverInfo.IsWhqlCertified ? "Yes" : "No")}");

						if (verbose)
						{
							System.Console.WriteLine($"   Download URL: {driverInfo.DownloadUrl}");
							System.Console.WriteLine($"   File Name: {driverInfo.FileName}");
						}
					}

					// Check if update is available
					if (string.IsNullOrEmpty(device.CurrentDriverVersion) ||
						!string.Equals(device.CurrentDriverVersion, driverInfo.Version, StringComparison.OrdinalIgnoreCase))
					{
						hasUpdates = true;
						if (!silent)
						{
							System.Console.WriteLine("   📦 Update Available!");
						}
					}
					else
					{
						if (!silent)
						{
							System.Console.WriteLine("   ✅ Driver is up to date");
						}
					}
				}
				else
				{
					if (!silent)
					{
						System.Console.WriteLine("   ❌ No compatible driver found");
					}
				}

				if (!silent)
				{
					System.Console.WriteLine();
				}
			}

			if (!silent)
			{
				if (hasUpdates)
				{
					System.Console.WriteLine("💡 Tip: Use 'NvidiaGet update' to install the latest drivers.");
				}
				else
				{
					System.Console.WriteLine("✅ All drivers are up to date!");
				}
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred during device detection");
			if (!silent)
			{
				System.Console.WriteLine($"❌ An error occurred: {ex.Message}");
				if (verbose)
				{
					System.Console.WriteLine($"   Stack trace: {ex.StackTrace}");
				}
			}
			return 1;
		}
	}
}
