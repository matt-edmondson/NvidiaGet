namespace NvidiaGet.Console.Commands;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using System.CommandLine;

/// <summary>
/// Command to get current OpenGL rendering GPU preferences
/// Reads from Windows GPU preferences (Windows 10/11) and NVIDIA-specific registry settings
/// </summary>
public class GetOpenGLGpuCommand : CommandBase
{
	private readonly ILogger<GetOpenGLGpuCommand> _logger;

	public Option<string?> ApplicationOption { get; private set; } = null!;

	public GetOpenGLGpuCommand(ILogger<GetOpenGLGpuCommand> logger)
		: base("get-opengl-gpu", "Get current OpenGL rendering GPU preferences")
	{
		_logger = logger ?? throw new ArgumentNullException(nameof(logger));

		ApplicationOption = new Option<string?>("--application", "-a")
		{
			Description = "Check preference for specific application (e.g., 'game.exe')"
		};

		Add(ApplicationOption);
	}

	public override async Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default)
	{
		string? application = parseResult.GetValue(ApplicationOption);

		try
		{
			if (!Silent)
			{
				System.Console.WriteLine("NVIDIA Driver Manager - Get OpenGL GPU");
				System.Console.WriteLine("======================================");

				if (!string.IsNullOrEmpty(application))
				{
					System.Console.WriteLine($"Checking OpenGL GPU preference for: {application}");
				}
				else
				{
					System.Console.WriteLine("Checking OpenGL GPU preferences...");
				}

				System.Console.WriteLine();
			}

			var preferences = await GetOpenGLGpuPreferences(application, cancellationToken);

			if (!preferences.Any())
			{
				if (!Silent)
				{
					System.Console.WriteLine("❌ No OpenGL GPU preferences found.");
					System.Console.WriteLine("   This could indicate:");
					System.Console.WriteLine("   • No GPU preferences have been set");
					System.Console.WriteLine("   • Windows Graphics Settings not configured");
					System.Console.WriteLine("   • Registry access permissions issue");
					System.Console.WriteLine();
					System.Console.WriteLine("💡 You can set preferences using:");
					System.Console.WriteLine("   NvidiaGet set-opengl-gpu high-performance    # Use NVIDIA GPU");
					System.Console.WriteLine("   NvidiaGet set-opengl-gpu integrated         # Use integrated graphics");
					System.Console.WriteLine("   NvidiaGet set-opengl-gpu auto               # Let Windows choose");
				}
				return 1;
			}

			if (!Silent)
			{
				System.Console.WriteLine("🖥️  OpenGL GPU Preferences:");
				System.Console.WriteLine();

				foreach (var (appName, preference, source) in preferences)
				{
					string preferenceText = preference switch
					{
						0 => "Auto-select (let Windows choose)",
						1 => "Integrated graphics (power saving)",
						2 => "High-performance GPU (NVIDIA)",
						_ => $"Unknown preference ({preference})"
					};

					System.Console.WriteLine($"   • {appName}");
					System.Console.WriteLine($"     GPU Preference: {preferenceText}");
					System.Console.WriteLine($"     Source: {source}");

					if (Verbose)
					{
						System.Console.WriteLine($"     Registry Value: GpuPreference={preference}");
					}

					System.Console.WriteLine();
				}

				System.Console.WriteLine("💡 To change OpenGL GPU preferences:");
				System.Console.WriteLine("   NvidiaGet set-opengl-gpu high-performance --application game.exe");
				System.Console.WriteLine("   NvidiaGet set-opengl-gpu integrated --global");
				System.Console.WriteLine("   NvidiaGet set-opengl-gpu auto --application *");
				System.Console.WriteLine();
				System.Console.WriteLine("🔗 You can also configure these in:");
				System.Console.WriteLine("   Windows Settings → System → Display → Graphics settings");
			}

			return 0;
		}
		catch (Exception ex)
		{
			_logger.LogError(ex, "An error occurred while getting OpenGL GPU preferences");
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

	private async Task<List<(string Application, int Preference, string Source)>> GetOpenGLGpuPreferences(string? specificApplication, CancellationToken cancellationToken)
	{
		if (!OperatingSystem.IsWindows())
			return new List<(string Application, int Preference, string Source)>();

		return await Task.Run(() =>
		{
			var results = new List<(string Application, int Preference, string Source)>();

			try
			{
				// Method 1: Read Windows GPU Preferences
				ReadWindowsGpuPreferences(results, specificApplication);

				// Method 2: Read NVIDIA-specific settings (if available)
				ReadNvidiaOpenGLPreferences(results);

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

	private void ReadWindowsGpuPreferences(List<(string Application, int Preference, string Source)> results, string? specificApplication)
	{
		if (!OperatingSystem.IsWindows())
			return;

		try
		{
			// Windows GPU preferences are stored in HKCU\Software\Microsoft\DirectX\UserGpuPreferences
			const string registryPath = @"Software\Microsoft\DirectX\UserGpuPreferences";

			using var key = Registry.CurrentUser.OpenSubKey(registryPath);
			if (key == null)
			{
				if (Verbose && !Silent)
				{
					System.Console.WriteLine($"   Registry key not found: HKCU\\{registryPath}");
				}
				return;
			}

			var valueNames = key.GetValueNames();

			if (!string.IsNullOrEmpty(specificApplication))
			{
				// Look for specific application
				var matchingNames = valueNames.Where(name =>
					string.Equals(name, specificApplication, StringComparison.OrdinalIgnoreCase) ||
					string.Equals(Path.GetFileName(name), specificApplication, StringComparison.OrdinalIgnoreCase)).ToArray();

				foreach (var valueName in matchingNames)
				{
					var value = key.GetValue(valueName)?.ToString();
					if (TryParseGpuPreference(value, out int preference))
					{
						results.Add((valueName, preference, "Windows GPU Preferences"));

						if (Verbose && !Silent)
						{
							System.Console.WriteLine($"   Found Windows GPU preference for {valueName}: {value}");
						}
					}
				}
			}
			else
			{
				// Read all preferences
				foreach (var valueName in valueNames)
				{
					var value = key.GetValue(valueName)?.ToString();
					if (TryParseGpuPreference(value, out int preference))
					{
						results.Add((valueName, preference, "Windows GPU Preferences"));

						if (Verbose && !Silent)
						{
							System.Console.WriteLine($"   Found Windows GPU preference for {valueName}: {value}");
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			if (Verbose && !Silent)
			{
				System.Console.WriteLine($"   Failed to read Windows GPU preferences: {ex.Message}");
			}
		}
	}

	private void ReadNvidiaOpenGLPreferences(List<(string Application, int Preference, string Source)> results)
	{
		if (!OperatingSystem.IsWindows())
			return;

		try
		{
			// Try to read NVIDIA-specific OpenGL preferences
			// This would be implementation-specific based on NVIDIA's registry structure

			// Method 1: Check OpenGL ICD registry
			const string openglRegistryPath = @"SOFTWARE\Khronos\OpenGL\Drivers";

			try
			{
				using var openglKey = Registry.LocalMachine.OpenSubKey(openglRegistryPath);
				if (openglKey != null)
				{
					// This would require specific knowledge of NVIDIA's OpenGL ICD implementation
					// For now, we'll focus on the Windows GPU preferences
					if (Verbose && !Silent)
					{
						System.Console.WriteLine($"   OpenGL ICD registry found but NVIDIA-specific reading not implemented");
					}
				}
			}
			catch (Exception ex)
			{
				if (Verbose && !Silent)
				{
					System.Console.WriteLine($"   OpenGL ICD registry access failed: {ex.Message}");
				}
			}

			// Method 2: Check NVIDIA Control Panel DRS settings
			// This would require parsing the DRS database or finding registry equivalents
			// For comprehensive implementation, this would be the next step
		}
		catch (Exception ex)
		{
			if (Verbose && !Silent)
			{
				System.Console.WriteLine($"   Failed to read NVIDIA OpenGL preferences: {ex.Message}");
			}
		}
	}

	private static bool TryParseGpuPreference(string? value, out int preference)
	{
		preference = 0;

		if (string.IsNullOrEmpty(value))
			return false;

		// Windows GPU preference format: "GpuPreference=X;" where X is 0, 1, or 2
		if (value.StartsWith("GpuPreference=", StringComparison.OrdinalIgnoreCase))
		{
			var preferenceStr = value.Substring(14).TrimEnd(';');
			return int.TryParse(preferenceStr, out preference) && preference >= 0 && preference <= 2;
		}

		return false;
	}
}
