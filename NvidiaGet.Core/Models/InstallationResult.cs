namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents the result of a driver installation
/// </summary>
public record InstallationResult
{
	/// <summary>
	/// Whether the installation was successful
	/// </summary>
	public required bool IsSuccess { get; init; }

	/// <summary>
	/// The exit code from the installer
	/// </summary>
	public int ExitCode { get; init; }

	/// <summary>
	/// Any error message if the installation failed
	/// </summary>
	public string? ErrorMessage { get; init; }

	/// <summary>
	/// Whether a system restart is required
	/// </summary>
	public bool RequiresRestart { get; init; }

	/// <summary>
	/// The installed driver version
	/// </summary>
	public string? InstalledVersion { get; init; }

	/// <summary>
	/// Duration of the installation process
	/// </summary>
	public TimeSpan InstallationDuration { get; init; }
}
