namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using System.CommandLine;

/// <summary>
/// Command to list installed NVIDIA driver versions
/// Note: Windows typically only allows one NVIDIA driver version at a time,
/// so this shows the currently installed version for each detected device.
/// </summary>
public class ListInstalledVersionsCommand : CommandBase
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly ILogger<ListInstalledVersionsCommand> _logger;

	public ListInstalledVersionsCommand(
		IDeviceDetectionService deviceDetectionService,
		ILogger<ListInstalledVersionsCommand> logger)
		: base("list-installed", "List installed NVIDIA driver versions")
	{
		_deviceDetectionService = deviceDetectionService ?? throw new ArgumentNullException(nameof(deviceDetectionService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Installed Versions");
				System.Console.WriteLine("==========================================");
				System.Console.WriteLine("Detecting installed NVIDIA driver versions...");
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

			var devicesWithDrivers = devices.Where(d => !string.IsNullOrEmpty(d.CurrentDriverVersion)).ToList();
			var devicesWithoutDrivers = devices.Where(d => string.IsNullOrEmpty(d.CurrentDriverVersion)).ToList();

			// Show devices with installed drivers
			if (devicesWithDrivers.Any())
			{
				if (!Silent)
				{
					System.Console.WriteLine("✅ Devices with Installed Drivers:");
					System.Console.WriteLine();
				}

				var groupedByVersion = devicesWithDrivers.GroupBy(d => d.CurrentDriverVersion!);

				foreach (var versionGroup in groupedByVersion.OrderByDescending(g => g.Key))
				{
					if (!Silent)
					{
						System.Console.WriteLine($"📦 Driver Version: {versionGroup.Key}");

						foreach (var device in versionGroup)
						{
							System.Console.WriteLine($"   🖥️  {device.DeviceName}");
							System.Console.WriteLine($"      Device Type: {device.DeviceType}");
							System.Console.WriteLine($"      Form Factor: {device.FormFactor}");

							if (Verbose)
							{
								System.Console.WriteLine($"      Device ID: {device.DeviceId}");
								System.Console.WriteLine($"      Supported: {device.IsSupported}");
							}

							System.Console.WriteLine();
						}
					}
				}

				if (!Silent)
				{
					var totalVersions = groupedByVersion.Count();
					var totalDevices = devicesWithDrivers.Count;

					System.Console.WriteLine($"📊 Summary: {totalVersions} driver version(s) installed across {totalDevices} device(s)");

					if (totalVersions > 1)
					{
						System.Console.WriteLine("💡 Note: Multiple driver versions detected. This is unusual for NVIDIA drivers.");
						System.Console.WriteLine("   Consider updating all devices to the same driver version.");
					}
				}
			}

			// Show devices without drivers
			if (devicesWithoutDrivers.Any())
			{
				if (!Silent)
				{
					if (devicesWithDrivers.Any())
					{
						System.Console.WriteLine();
						System.Console.WriteLine("==========================================");
						System.Console.WriteLine();
					}

					System.Console.WriteLine("❌ Devices without Detected Drivers:");
					System.Console.WriteLine();

					foreach (var device in devicesWithoutDrivers)
					{
						System.Console.WriteLine($"   🖥️  {device.DeviceName}");
						System.Console.WriteLine($"      Device Type: {device.DeviceType}");
						System.Console.WriteLine($"      Form Factor: {device.FormFactor}");
						System.Console.WriteLine($"      Status: No driver detected or driver not recognized");

						if (Verbose)
						{
							System.Console.WriteLine($"      Device ID: {device.DeviceId}");
							System.Console.WriteLine($"      Supported: {device.IsSupported}");
						}

						System.Console.WriteLine();
					}

					System.Console.WriteLine("💡 To install drivers for these devices, use:");
					System.Console.WriteLine("   • NvidiaGet install-latest");
					System.Console.WriteLine("   • NvidiaGet update");
				}
			}

			if (!Silent && !devicesWithDrivers.Any() && !devicesWithoutDrivers.Any())
			{
				System.Console.WriteLine("❌ No NVIDIA driver information could be retrieved.");
				System.Console.WriteLine("   This may indicate a system configuration issue.");
			}

			// Additional system information in verbose mode
			if (Verbose && !Silent)
			{
				System.Console.WriteLine();
				System.Console.WriteLine("==========================================");
				System.Console.WriteLine("System Information:");
				System.Console.WriteLine($"Operating System: {Environment.OSVersion}");
				System.Console.WriteLine($"System Architecture: {Environment.Is64BitOperatingSystem switch { true => "64-bit", false => "32-bit" }}");
				System.Console.WriteLine($"Process Architecture: {Environment.Is64BitProcess switch { true => "64-bit", false => "32-bit" }}");
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while listing installed driver versions");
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
