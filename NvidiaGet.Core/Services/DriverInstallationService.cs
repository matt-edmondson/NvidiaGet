namespace NvidiaGet.Core.Services;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for installing NVIDIA drivers silently
/// </summary>
public class DriverInstallationService : IDriverInstallationService
{
	private const int InstallationTimeoutMinutes = 30;

	// Common NVIDIA installer exit codes
	private static readonly Dictionary<int, string> ExitCodeMessages = new()
	{
		{ 0, "Installation completed successfully" },
		{ 1, "Installation completed with reboot required" },
		{ 2, "Installation failed" },
		{ 3, "Installation cancelled by user" },
		{ 4, "Invalid command line parameters" },
		{ 5, "Installation failed due to insufficient privileges" },
		{ 6, "Installation failed due to system requirements not met" },
		{ 7, "Installation failed due to incompatible hardware" },
		{ -1, "Installation process terminated unexpectedly" }
	};

	/// <inheritdoc />
	public async Task<InstallationResult> InstallDriverAsync(
		string driverFilePath,
		bool silentInstall = true,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrEmpty(driverFilePath);

		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = "Driver installation is only supported on Windows",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}

		if (!File.Exists(driverFilePath))
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = $"Driver file not found: {driverFilePath}",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}

		if (!IsElevated())
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = 5,
				ErrorMessage = "Installation requires administrator privileges",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}

		var stopwatch = Stopwatch.StartNew();

		try
		{
			var arguments = BuildInstallationArguments(driverFilePath, silentInstall);
			var result = await RunInstallationProcessAsync(driverFilePath, arguments, cancellationToken);

			stopwatch.Stop();

			var isSuccess = result.ExitCode == 0 || result.ExitCode == 1; // 1 means success with reboot required
			var requiresRestart = result.ExitCode == 1 || await CheckIfRestartRequiredAsync();
			var installedVersion = isSuccess ? await GetInstalledDriverVersionAsync() : null;

			return new InstallationResult
			{
				IsSuccess = isSuccess,
				ExitCode = result.ExitCode,
				ErrorMessage = isSuccess ? null : GetErrorMessage(result.ExitCode, result.ErrorOutput),
				RequiresRestart = requiresRestart,
				InstalledVersion = installedVersion,
				InstallationDuration = stopwatch.Elapsed
			};
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			stopwatch.Stop();

			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = $"Installation failed with exception: {ex.Message}",
				RequiresRestart = false,
				InstallationDuration = stopwatch.Elapsed
			};
		}
	}

	/// <inheritdoc />
	public bool IsElevated()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return false;
		}

		try
		{
			using var identity = WindowsIdentity.GetCurrent();
			var principal = new WindowsPrincipal(identity);
			return principal.IsInRole(WindowsBuiltInRole.Administrator);
		}
		catch
		{
			return false;
		}
	}

	/// <inheritdoc />
	public async Task<InstallationResult> UninstallCurrentDriverAsync(CancellationToken cancellationToken = default)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = "Driver uninstallation is only supported on Windows",
				RequiresRestart = false,
				InstallationDuration = TimeSpan.Zero
			};
		}

		var stopwatch = Stopwatch.StartNew();

		try
		{
			// Use Windows Programs and Features to uninstall NVIDIA drivers
			var uninstallCommand = "wmic";
			var arguments = "product where \"name like '%NVIDIA%'\" call uninstall /nointeractive";

			var result = await RunProcessAsync(uninstallCommand, arguments, TimeSpan.FromMinutes(15), cancellationToken);
			stopwatch.Stop();

			var isSuccess = result.ExitCode == 0;

			return new InstallationResult
			{
				IsSuccess = isSuccess,
				ExitCode = result.ExitCode,
				ErrorMessage = isSuccess ? null : $"Uninstallation failed: {result.ErrorOutput}",
				RequiresRestart = true, // Uninstalling drivers usually requires restart
				InstallationDuration = stopwatch.Elapsed
			};
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			stopwatch.Stop();

			return new InstallationResult
			{
				IsSuccess = false,
				ExitCode = -1,
				ErrorMessage = $"Uninstallation failed with exception: {ex.Message}",
				RequiresRestart = false,
				InstallationDuration = stopwatch.Elapsed
			};
		}
	}

	private static string BuildInstallationArguments(string driverFilePath, bool silentInstall)
	{
		if (!silentInstall)
		{
			return string.Empty;
		}

		// NVIDIA installer silent installation parameters
		var arguments = new List<string>
		{
			"-s",           // Silent installation
            "-noreboot",    // Don't automatically reboot
            "-nogfxui",     // Don't show graphics UI
            "-clean"        // Clean installation (removes old drivers)
        };

		return string.Join(" ", arguments);
	}

	private async Task<ProcessResult> RunInstallationProcessAsync(
		string filePath,
		string arguments,
		CancellationToken cancellationToken)
	{
		var timeout = TimeSpan.FromMinutes(InstallationTimeoutMinutes);
		return await RunProcessAsync(filePath, arguments, timeout, cancellationToken);
	}

	private static async Task<ProcessResult> RunProcessAsync(
		string fileName,
		string arguments,
		TimeSpan timeout,
		CancellationToken cancellationToken)
	{
		using var process = new Process();
		process.StartInfo = new ProcessStartInfo
		{
			FileName = fileName,
			Arguments = arguments,
			UseShellExecute = false,
			RedirectStandardOutput = true,
			RedirectStandardError = true,
			CreateNoWindow = true,
			Verb = "runas" // Run as administrator
		};

		var outputBuilder = new System.Text.StringBuilder();
		var errorBuilder = new System.Text.StringBuilder();

		process.OutputDataReceived += (_, e) =>
		{
			if (e.Data != null)
				outputBuilder.AppendLine(e.Data);
		};

		process.ErrorDataReceived += (_, e) =>
		{
			if (e.Data != null)
				errorBuilder.AppendLine(e.Data);
		};

		process.Start();
		process.BeginOutputReadLine();
		process.BeginErrorReadLine();

		try
		{
			var processTask = process.WaitForExitAsync(cancellationToken);
			var timeoutTask = Task.Delay(timeout, cancellationToken);

			var completedTask = await Task.WhenAny(processTask, timeoutTask);

			if (completedTask == timeoutTask)
			{
				try
				{
					process.Kill(true);
				}
				catch
				{
					// Ignore kill errors
				}

				throw new TimeoutException($"Process timed out after {timeout.TotalMinutes} minutes");
			}

			await processTask; // Wait for the process to actually exit
		}
		catch (OperationCanceledException)
		{
			try
			{
				process.Kill(true);
			}
			catch
			{
				// Ignore kill errors
			}
			throw;
		}

		return new ProcessResult
		{
			ExitCode = process.ExitCode,
			StandardOutput = outputBuilder.ToString(),
			ErrorOutput = errorBuilder.ToString()
		};
	}

	private static string GetErrorMessage(int exitCode, string errorOutput)
	{
		var baseMessage = ExitCodeMessages.TryGetValue(exitCode, out var message)
			? message
			: $"Unknown error (exit code: {exitCode})";

		return string.IsNullOrEmpty(errorOutput)
			? baseMessage
			: $"{baseMessage}. Details: {errorOutput}";
	}

	private static async Task<bool> CheckIfRestartRequiredAsync()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return false;
		}

		// Check Windows registry for pending restart indicators
		try
		{
			await Task.Yield();

			using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
				@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired");

			return key != null;
		}
		catch
		{
			// Default to requiring restart for safety
			return true;
		}
	}

	private static async Task<string?> GetInstalledDriverVersionAsync()
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return null;
		}

		try
		{
			await Task.Yield();

			// Try to get NVIDIA driver version from registry
			using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
				@"SOFTWARE\NVIDIA Corporation\Global\DisplayDriver");

			return key?.GetValue("Version")?.ToString();
		}
		catch
		{
			return null;
		}
	}

	private record ProcessResult
	{
		public required int ExitCode { get; init; }
		public required string StandardOutput { get; init; }
		public required string ErrorOutput { get; init; }
	}
}
