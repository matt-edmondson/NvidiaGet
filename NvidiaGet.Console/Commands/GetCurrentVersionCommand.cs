namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using System.CommandLine;

/// <summary>
/// Command to get the current NVIDIA driver version
/// </summary>
public class GetCurrentVersionCommand : CommandBase
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly ILogger<GetCurrentVersionCommand> _logger;

	public GetCurrentVersionCommand(IDeviceDetectionService deviceDetectionService, ILogger<GetCurrentVersionCommand> logger)
		: base("current-version", "Get the current NVIDIA driver version")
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
				System.Console.WriteLine("NVIDIA Driver Manager - Current Version");
				System.Console.WriteLine("=====================================");
				System.Console.WriteLine("Detecting current NVIDIA driver versions...");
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

					if (!string.IsNullOrEmpty(device.CurrentDriverVersion))
					{
						System.Console.WriteLine($"   ✅ Current Driver: {device.CurrentDriverVersion}");
					}
					else
					{
						System.Console.WriteLine("   ❌ Current Driver: Unknown/Not Detected");
					}

					if (Verbose)
					{
						System.Console.WriteLine($"   Device ID: {device.DeviceId}");
						System.Console.WriteLine($"   Supported: {device.IsSupported}");
					}

					System.Console.WriteLine();
				}
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while getting current driver version");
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
