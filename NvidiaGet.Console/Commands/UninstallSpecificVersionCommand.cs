namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using System.CommandLine;

/// <summary>
/// Command to uninstall a specific NVIDIA driver version
/// Note: This command currently delegates to uninstalling the current driver,
/// as Windows typically only allows one NVIDIA driver version at a time.
/// </summary>
public class UninstallSpecificVersionCommand : CommandBase
{
	private readonly IDeviceDetectionService _deviceDetectionService;
	private readonly IDriverInstallationService _installationService;
	private readonly ILogger<UninstallSpecificVersionCommand> _logger;

	public Argument<string> VersionArgument { get; private set; } = null!;
	public Option<bool> ForceOption { get; private set; } = null!;
	public Option<bool> SkipElevationCheckOption { get; private set; } = null!;

	public UninstallSpecificVersionCommand(
		IDeviceDetectionService deviceDetectionService,
		IDriverInstallationService installationService,
		ILogger<UninstallSpecificVersionCommand> logger)
		: base("uninstall-version", "Uninstall a specific NVIDIA driver version")
	{
		_deviceDetectionService = deviceDetectionService ?? throw new ArgumentNullException(nameof(deviceDetectionService));
		_installationService = installationService ?? throw new ArgumentNullException(nameof(installationService));
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific arguments and options
		VersionArgument = new Argument<string>("version")
		{
			Description = "The specific driver version to uninstall (e.g., '537.13')"
		};

		ForceOption = new Option<bool>("--force", "-f")
		{
			Description = "Force uninstallation without confirmation prompts"
		};

		SkipElevationCheckOption = new Option<bool>("--skip-elevation-check")
		{
			Description = "Skip administrator privilege check (not recommended)"
		};

		Add(VersionArgument);
		Add(ForceOption);
		Add(SkipElevationCheckOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		string targetVersion = parseResult.GetValue(VersionArgument)!;
		bool force = parseResult.GetValue(ForceOption);
		bool skipElevationCheck = parseResult.GetValue(SkipElevationCheckOption);

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Uninstall Specific Version");
				System.Console.WriteLine("==================================================");
				System.Console.WriteLine($"Uninstalling NVIDIA driver version {targetVersion}...");
				System.Console.WriteLine();
			}

			// Check for admin privileges first
			if (!skipElevationCheck && !_installationService.IsElevated())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ Administrator privileges required for driver uninstallation.");
					System.Console.WriteLine("   Please run this command as Administrator.");
					System.Console.WriteLine();
					System.Console.WriteLine("How to run as Administrator:");
					System.Console.WriteLine("   1. Right-click on Command Prompt or PowerShell");
					System.Console.WriteLine("   2. Select 'Run as administrator'");
					System.Console.WriteLine("   3. Navigate to the application directory");
					System.Console.WriteLine("   4. Run the command again");
					System.Console.WriteLine();
					System.Console.WriteLine("Or use --skip-elevation-check (not recommended)");
				}

				return 1;
			}

			// Detect current devices and check versions
			var devices = await _deviceDetectionService.DetectDevicesAsync(cancellationToken);

			if (!devices.Any())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ No NVIDIA devices found on this system.");
					System.Console.WriteLine("   There may be no NVIDIA drivers to uninstall.");
				}

				return 1;
			}

			// Check if the target version is currently installed
			bool targetVersionFound = false;
			if (!Silent)
			{
				System.Console.WriteLine("🖥️  Checking current NVIDIA driver versions:");
			}

			foreach (var device in devices)
			{
				if (!Silent)
				{
					System.Console.WriteLine($"   • {device.DeviceName}");
					if (!string.IsNullOrEmpty(device.CurrentDriverVersion))
					{
						System.Console.WriteLine($"     Current Driver: {device.CurrentDriverVersion}");
						if (string.Equals(device.CurrentDriverVersion, targetVersion, StringComparison.OrdinalIgnoreCase))
						{
							targetVersionFound = true;
						}
					}
					else
					{
						System.Console.WriteLine($"     Current Driver: Unknown/Not Detected");
					}
				}
			}

			if (!Silent)
			{
				System.Console.WriteLine();
			}

			// Check if the target version is installed
			if (!targetVersionFound)
			{
				if (!Silent)
				{
					System.Console.WriteLine($"❌ Driver version {targetVersion} is not currently installed.");
					System.Console.WriteLine("   Currently installed versions:");
					foreach (var device in devices.Where(d => !string.IsNullOrEmpty(d.CurrentDriverVersion)))
					{
						System.Console.WriteLine($"   • {device.DeviceName}: {device.CurrentDriverVersion}");
					}
					System.Console.WriteLine();
					System.Console.WriteLine("💡 Note: Windows typically only allows one NVIDIA driver version at a time.");
					System.Console.WriteLine("   Use 'NvidiaGet uninstall-current' to remove the currently installed driver.");
				}

				return 1;
			}

			// Show warning about driver uninstallation
			if (!Silent)
			{
				System.Console.WriteLine($"✅ Found driver version {targetVersion} currently installed.");
				System.Console.WriteLine();
			}

			// Confirmation prompt (unless force is specified or running silently)
			if (!force && !Silent)
			{
				System.Console.WriteLine("⚠️  WARNING: This will uninstall NVIDIA drivers from your system.");
				System.Console.WriteLine("   Your display may revert to basic graphics functionality.");
				System.Console.WriteLine("   You may need to restart your computer after uninstallation.");
				System.Console.WriteLine();
				System.Console.WriteLine("💡 Note: Windows typically only allows one NVIDIA driver version at a time.");
				System.Console.WriteLine("   This will uninstall the currently active driver.");
				System.Console.WriteLine();
				System.Console.Write($"Are you sure you want to uninstall driver version {targetVersion}? (y/N): ");

				var response = System.Console.ReadLine();
				if (!string.Equals(response?.Trim(), "y", StringComparison.OrdinalIgnoreCase) &&
					!string.Equals(response?.Trim(), "yes", StringComparison.OrdinalIgnoreCase))
				{
					System.Console.WriteLine("❌ Uninstallation cancelled by user.");
					return 1;
				}

				System.Console.WriteLine();
			}

			if (!Silent)
			{
				System.Console.WriteLine($"🗑️  Starting uninstallation of driver version {targetVersion}...");
			}

			// Perform uninstallation (currently delegates to uninstalling current driver)
			var result = await _installationService.UninstallCurrentDriverAsync(cancellationToken);

			if (result.IsSuccess)
			{
				if (!Silent)
				{
					System.Console.WriteLine($"✅ NVIDIA driver version {targetVersion} uninstalled successfully in {result.InstallationDuration.TotalMinutes:F1} minutes!");

					if (result.RequiresRestart)
					{
						System.Console.WriteLine("🔄 System restart required to complete the uninstallation.");
						System.Console.WriteLine("   Please restart your computer when convenient.");
					}

					System.Console.WriteLine();
					System.Console.WriteLine("💡 Note: Your display may be using basic graphics drivers now.");
					System.Console.WriteLine("   To restore full graphics functionality, install new NVIDIA drivers using:");
					System.Console.WriteLine("   • NvidiaGet install-latest");
					System.Console.WriteLine("   • NvidiaGet update");
				}

				return 0;
			}
			else
			{
				if (!Silent)
				{
					System.Console.WriteLine($"❌ Driver uninstallation failed (Exit Code: {result.ExitCode})");

					if (!string.IsNullOrEmpty(result.ErrorMessage))
					{
						System.Console.WriteLine($"📝 Error: {result.ErrorMessage}");
					}

					System.Console.WriteLine();
					System.Console.WriteLine("💡 Troubleshooting tips:");
					System.Console.WriteLine("   • Ensure you're running as Administrator");
					System.Console.WriteLine("   • Close all graphics-intensive applications");
					System.Console.WriteLine("   • Try uninstalling through Windows Settings > Apps");
					System.Console.WriteLine("   • Use Display Driver Uninstaller (DDU) as a last resort");
				}

				return 1;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while uninstalling specific driver version");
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
