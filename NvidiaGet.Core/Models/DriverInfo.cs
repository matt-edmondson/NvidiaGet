namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents information about an NVIDIA driver
/// </summary>
public record DriverInfo
{
	/// <summary>
	/// The driver version (e.g., "537.13")
	/// </summary>
	public required string Version { get; init; }

	/// <summary>
	/// The release date of the driver
	/// </summary>
	public required DateTime ReleaseDate { get; init; }

	/// <summary>
	/// The download URL for the driver
	/// </summary>
	public required string DownloadUrl { get; init; }

	/// <summary>
	/// The filename of the driver installer
	/// </summary>
	public required string FileName { get; init; }

	/// <summary>
	/// The file size in bytes
	/// </summary>
	public long FileSizeBytes { get; init; }

	/// <summary>
	/// Whether this is a WHQL certified driver
	/// </summary>
	public bool IsWhqlCertified { get; init; } = true;

	/// <summary>
	/// Release notes or description
	/// </summary>
	public string? ReleaseNotes { get; init; }

	/// <summary>
	/// Supported operating systems
	/// </summary>
	public IReadOnlyList<string> SupportedOperatingSystems { get; init; } = Array.Empty<string>();

	/// <summary>
	/// Supported device types
	/// </summary>
	public IReadOnlyList<DeviceType> SupportedDeviceTypes { get; init; } = Array.Empty<DeviceType>();

	/// <summary>
	/// The driver branch/SKU (Game Ready, Studio, or Workstation)
	/// </summary>
	public DriverBranch Branch { get; init; } = DriverBranch.Unknown;

	/// <summary>
	/// Gets a formatted display string for the driver
	/// </summary>
	/// <returns>Formatted driver information</returns>
	public string GetDisplayString()
	{
		var branchText = Branch != DriverBranch.Unknown ? $" ({Branch.GetDisplayName()})" : "";
		var whqlText = IsWhqlCertified ? " WHQL" : " Beta";
		return $"{Version}{branchText}{whqlText}";
	}
}
