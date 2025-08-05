namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.CommandLine;

/// <summary>
/// Command to get current NVIDIA power management mode
/// This is a simplified implementation focusing on the most requested 3D setting
/// </summary>
public class GetPowerModeCommand : CommandBase
{
	private readonly ILogger<GetPowerModeCommand> _logger;

	public GetPowerModeCommand(ILogger<GetPowerModeCommand> logger)
		: base("get-power-mode", "Get current NVIDIA power management mode")
	{
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Get Power Mode");
				System.Console.WriteLine("======================================");
				System.Console.WriteLine("Checking current NVIDIA power management mode...");
				System.Console.WriteLine();
			}

			var powerModes = await GetPowerManagementModes(cancellationToken);

			if (!powerModes.Any())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ No NVIDIA GPU power settings found.");
					System.Console.WriteLine("   This could indicate:");
					System.Console.WriteLine("   • No NVIDIA drivers installed");
					System.Console.WriteLine("   • NVIDIA GPU not properly detected");
					System.Console.WriteLine("   • Registry access permissions issue");
				}
				return 1;
			}

			if (!Silent)
			{
				System.Console.WriteLine("🖥️  NVIDIA GPU Power Management Settings:");
				System.Console.WriteLine();

				foreach (var (description, powerMode) in powerModes)
				{
					string modeText = powerMode switch
					{
						0 => "Adaptive (balanced performance and power)",
						1 => "Prefer maximum performance (highest performance)",
						2 => "Optimal power (power saving mode)",
						_ => $"Unknown mode ({powerMode})"
					};

					System.Console.WriteLine($"   • {description}");
					System.Console.WriteLine($"     Power Mode: {modeText}");

					if (Verbose)
					{
						System.Console.WriteLine($"     Registry Value: {powerMode}");
					}

					System.Console.WriteLine();
				}

				System.Console.WriteLine("💡 To change power mode, use:");
				System.Console.WriteLine("   NvidiaGet set-power-mode adaptive     # Balanced");
				System.Console.WriteLine("   NvidiaGet set-power-mode maximum      # High performance");
				System.Console.WriteLine("   NvidiaGet set-power-mode optimal      # Power saving");
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while getting power management mode");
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

	private async Task<List<(string Description, int PowerMode)>> GetPowerManagementModes(CancellationToken cancellationToken)
	{
		if (!OperatingSystem.IsWindows())
			return new List<(string Description, int PowerMode)>();

		return await Task.Run(() =>
{
	var results = new List<(string Description, int PowerMode)>();

	try
	{
		if (!OperatingSystem.IsWindows())
			return results;

		// NVIDIA GPU registry path
		const string registryPath = @"SYSTEM\CurrentControlSet\Control\Class\{4D36E968-E325-11CE-BFC1-08002BE10318}";

		using var baseKey = Registry.LocalMachine.OpenSubKey(registryPath);
		if (baseKey == null)
		{
			if (Verbose && !Silent)
			{
				System.Console.WriteLine($"   Registry path not found: HKLM\\{registryPath}");
			}
			return results;
		}

		var subKeyNames = baseKey.GetSubKeyNames().Where(name => name.All(char.IsDigit)).ToArray();

		foreach (var subKeyName in subKeyNames)
		{
			try
			{
				using var subKey = baseKey.OpenSubKey(subKeyName);
				if (subKey == null) continue;

				// Check if this is an NVIDIA GPU
				var driverDesc = subKey.GetValue("DriverDesc")?.ToString();
				if (string.IsNullOrEmpty(driverDesc) || !driverDesc.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase))
				{
					continue;
				}

				// Get the PowerMizerEnable value
				var powerModeValue = subKey.GetValue("PowerMizerEnable");
				if (powerModeValue != null)
				{
					int powerMode = Convert.ToInt32(powerModeValue);
					results.Add((driverDesc, powerMode));

					if (Verbose && !Silent)
					{
						System.Console.WriteLine($"   Found NVIDIA GPU: {driverDesc} (key: {subKeyName}, PowerMizerEnable: {powerMode})");
					}
				}
				else
				{
					// Default to adaptive if not set
					results.Add((driverDesc, 0));

					if (Verbose && !Silent)
					{
						System.Console.WriteLine($"   Found NVIDIA GPU: {driverDesc} (key: {subKeyName}, PowerMizerEnable: not set, defaulting to 0)");
					}
				}
			}
			catch (Exception ex)
			{
				if (Verbose && !Silent)
				{
					System.Console.WriteLine($"   Failed to read registry key {subKeyName}: {ex.Message}");
				}
			}
		}

		return results;
	}
	catch (Exception ex)
	{
		if (Verbose && !Silent)
		{
			System.Console.WriteLine($"   Registry operation failed: {ex.Message}");
		}
		return results;
	}
}, cancellationToken);
	}
}
