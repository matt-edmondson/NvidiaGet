namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.CommandLine;
using System.Security.Principal;

/// <summary>
/// Command to set NVIDIA power management mode
/// This is a simplified implementation focusing on the most requested 3D setting
/// </summary>
public class SetPowerModeCommand : CommandBase
{
	private readonly ILogger<SetPowerModeCommand> _logger;

	public Argument<string> PowerModeArgument { get; private set; } = null!;
	public Option<bool> ForceOption { get; private set; } = null!;

	private static readonly Dictionary<string, int> PowerModeMap = new(StringComparer.OrdinalIgnoreCase)
	{
		{ "adaptive", 0 },
		{ "auto", 0 },
		{ "maximum", 1 },
		{ "max", 1 },
		{ "performance", 1 },
		{ "prefer-maximum-performance", 1 },
		{ "optimal", 2 },
		{ "power", 2 },
		{ "optimal-power", 2 }
	};

	public SetPowerModeCommand(ILogger<SetPowerModeCommand> logger)
		: base("set-power-mode", "Set NVIDIA power management mode (Adaptive/Maximum Performance/Optimal Power)")
	{
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		// Add command-specific arguments and options
		PowerModeArgument = new Argument<string>("power-mode")
		{
			Description = "Power mode: adaptive/auto, maximum/max/performance, optimal/power"
		};

		ForceOption = new Option<bool>("--force", "-f")
		{
			Description = "Apply setting without confirmation prompt"
		};

		Add(PowerModeArgument);
		Add(ForceOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		string powerMode = parseResult.GetValue(PowerModeArgument)!.ToLowerInvariant();
		bool force = parseResult.GetValue(ForceOption);

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Set Power Mode");
				System.Console.WriteLine("======================================");
				System.Console.WriteLine($"Setting NVIDIA power management mode to: {powerMode}");
				System.Console.WriteLine();
			}

			// Validate power mode
			if (!PowerModeMap.TryGetValue(powerMode, out int powerModeValue))
			{
				if (!Silent)
				{
					System.Console.WriteLine($"❌ Invalid power mode: {powerMode}");
					System.Console.WriteLine();
					System.Console.WriteLine("Valid options:");
					System.Console.WriteLine("   • adaptive, auto          - Adaptive power management");
					System.Console.WriteLine("   • maximum, max, performance - Prefer maximum performance");
					System.Console.WriteLine("   • optimal, power          - Optimal power");
				}
				return 1;
			}

			// Check for admin privileges
			if (!IsRunningAsAdministrator())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ Administrator privileges required to modify NVIDIA power settings.");
					System.Console.WriteLine("   Please run this command as Administrator.");
					System.Console.WriteLine();
					System.Console.WriteLine("How to run as Administrator:");
					System.Console.WriteLine("   1. Right-click on Command Prompt or PowerShell");
					System.Console.WriteLine("   2. Select 'Run as administrator'");
					System.Console.WriteLine("   3. Navigate to the application directory");
					System.Console.WriteLine("   4. Run the command again");
				}
				return 1;
			}

			// Show confirmation (unless force is specified or running silently)
			if (!force && !Silent)
			{
				string modeDescription = powerModeValue switch
				{
					0 => "Adaptive (balanced performance and power)",
					1 => "Prefer maximum performance (highest performance, more power)",
					2 => "Optimal power (power saving, reduced performance)",
					_ => "Unknown"
				};

				System.Console.WriteLine($"⚠️  About to change NVIDIA power management mode to: {modeDescription}");
				System.Console.WriteLine("   This setting affects all NVIDIA GPUs and applications.");
				System.Console.WriteLine("   Changes take effect immediately but may require application restart.");
				System.Console.WriteLine();
				System.Console.Write("Continue? (y/N): ");

				var response = System.Console.ReadLine();
				if (!string.Equals(response?.Trim(), "y", StringComparison.OrdinalIgnoreCase) &&
					!string.Equals(response?.Trim(), "yes", StringComparison.OrdinalIgnoreCase))
				{
					System.Console.WriteLine("❌ Operation cancelled by user.");
					return 1;
				}

				System.Console.WriteLine();
			}

			if (!Silent)
			{
				System.Console.WriteLine("🔧 Applying power management setting...");
			}

			// Apply the setting via registry
			bool success = await SetPowerManagementMode(powerModeValue, cancellationToken);

			if (success)
			{
				string modeDescription = powerModeValue switch
				{
					0 => "Adaptive",
					1 => "Prefer maximum performance",
					2 => "Optimal power",
					_ => "Unknown"
				};

				if (!Silent)
				{
					System.Console.WriteLine($"✅ NVIDIA power management mode set to: {modeDescription}");
					System.Console.WriteLine();
					System.Console.WriteLine("💡 Notes:");
					System.Console.WriteLine("   • Changes take effect immediately for new applications");
					System.Console.WriteLine("   • Running applications may need to be restarted");
					System.Console.WriteLine("   • You can verify the setting in NVIDIA Control Panel → Manage 3D settings");
					System.Console.WriteLine("   • Use 'NvidiaGet get-power-mode' to verify the current setting");
				}

				return 0;
			}
			else
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ Failed to apply power management setting.");
					System.Console.WriteLine("   The registry key may not exist or access was denied.");
					System.Console.WriteLine();
					System.Console.WriteLine("💡 Troubleshooting:");
					System.Console.WriteLine("   • Ensure NVIDIA drivers are properly installed");
					System.Console.WriteLine("   • Try running as Administrator");
					System.Console.WriteLine("   • Check Windows Event Log for detailed error information");
				}

				return 1;
			}
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while setting power management mode");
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

	private static bool IsRunningAsAdministrator()
	{
		try
		{
			if (!OperatingSystem.IsWindows())
				return false;

			var identity = WindowsIdentity.GetCurrent();
			var principal = new WindowsPrincipal(identity);
			return principal.IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	private async Task<bool> SetPowerManagementMode(int powerModeValue, CancellationToken cancellationToken)
	{
		if (!OperatingSystem.IsWindows())
			return false;

		return await Task.Run(() =>
{
	try
	{
		if (!OperatingSystem.IsWindows())
			return false;

		// NVIDIA GPU registry path
		const string registryPath = @"SYSTEM\CurrentControlSet\Control\Class\{4D36E968-E325-11CE-BFC1-08002BE10318}";

		// Try to find NVIDIA GPU entries (usually 0000, 0001, etc.)
		using var baseKey = Registry.LocalMachine.OpenSubKey(registryPath);
		if (baseKey == null)
		{
			if (Verbose && !Silent)
			{
				System.Console.WriteLine($"   Registry path not found: HKLM\\{registryPath}");
			}
			return false;
		}

		bool anySuccess = false;
		var subKeyNames = baseKey.GetSubKeyNames().Where(name => name.All(char.IsDigit)).ToArray();

		foreach (var subKeyName in subKeyNames)
		{
			try
			{
				using var subKey = baseKey.OpenSubKey(subKeyName, true);
				if (subKey == null) continue;

				// Check if this is an NVIDIA GPU (look for NVIDIA in driver description)
				var driverDesc = subKey.GetValue("DriverDesc")?.ToString();
				if (string.IsNullOrEmpty(driverDesc) || !driverDesc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				// Set the PowerMizerEnable value
				subKey.SetValue("PowerMizerEnable", powerModeValue, RegistryValueKind.DWord);

				if (Verbose && !Silent)
				{
					System.Console.WriteLine($"   Set PowerMizerEnable={powerModeValue} for {driverDesc} (key: {subKeyName})");
				}

				anySuccess = true;
			}
			catch (Exception ex)
			{
				if (Verbose && !Silent)
				{
					System.Console.WriteLine($"   Failed to modify registry key {subKeyName}: {ex.Message}");
				}
			}
		}

		return anySuccess;
	}
	catch (Exception ex)
	{
		if (Verbose && !Silent)
		{
			System.Console.WriteLine($"   Registry operation failed: {ex.Message}");
		}
		return false;
	}
}, cancellationToken);
	}
}
