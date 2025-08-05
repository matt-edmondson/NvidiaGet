namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;

using NvidiaGet.Core.Interfaces;

using System.CommandLine;

/// <summary>
/// Command to detect NVIDIA devices and check for available driver updates
/// </summary>
public class DetectCommand : CommandBase
{
	private readonly INvidiaDriverManager _driverManager;
	private readonly ILogger<DetectCommand> _logger;

	public DetectCommand(INvidiaDriverManager driverManager, ILogger<DetectCommand> logger)
		: base("detect", "Detect NVIDIA devices and check for available driver updates")
	{
		_driverManager = driverManager ?? throw new ArgumentNullException(nameof(driverManager));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager");
				System.Console.WriteLine("====================");
				System.Console.WriteLine("Detecting NVIDIA devices and checking for available drivers...");
				System.Console.WriteLine();
			}

			var deviceDriverMap = await _driverManager.DiscoverLatestDriversAsync(cancellationToken);

			if (!deviceDriverMap.Any())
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

			var hasUpdates = false;

			foreach (var (device, driverInfo) in deviceDriverMap)
			{
				if (!Silent)
				{
					System.Console.WriteLine($"🔍 Found Device: {device.DeviceName}");
					System.Console.WriteLine($"   Device Type: {device.DeviceType}");
					System.Console.WriteLine($"   Form Factor: {device.FormFactor}");
					System.Console.WriteLine($"   Current Driver: {device.CurrentDriverVersion ?? "Unknown"}");

					if (Verbose)
					{
						System.Console.WriteLine($"   Device ID: {device.DeviceId}");
						System.Console.WriteLine($"   Supported: {device.IsSupported}");
					}
				}

				if (driverInfo != null)
				{
					if (!Silent)
					{
						System.Console.WriteLine($"   ✅ Latest Driver: {driverInfo.Version}");
						System.Console.WriteLine($"   Release Date: {driverInfo.ReleaseDate:yyyy-MM-dd}");
						System.Console.WriteLine($"   Download Size: {driverInfo.FileSizeBytes / (1024 * 1024):F1} MB");
						System.Console.WriteLine($"   WHQL Certified: {(driverInfo.IsWhqlCertified ? "Yes" : "No")}");

						if (Verbose)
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
						if (!Silent)
						{
							System.Console.WriteLine("   📦 Update Available!");
						}
					}
					else
					{
						if (!Silent)
						{
							System.Console.WriteLine("   ✅ Driver is up to date");
						}
					}
				}
				else
				{
					if (!Silent)
					{
						System.Console.WriteLine("   ❌ No compatible driver found");
					}
				}

				if (!Silent)
				{
					System.Console.WriteLine();
				}
			}

			if (!Silent)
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
