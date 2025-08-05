namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents the different NVIDIA driver branches/SKUs
/// </summary>
public enum DriverBranch
{
	/// <summary>
	/// Unknown or unspecified driver branch
	/// </summary>
	Unknown,

	/// <summary>
	/// Game Ready Drivers - Optimized for gaming, frequent updates with latest game optimizations
	/// Best for: Gaming, consumer GeForce cards
	/// Update frequency: Bi-weekly or as needed for new games
	/// </summary>
	GameReady,

	/// <summary>
	/// Studio Drivers - Optimized for content creation, stability-focused releases
	/// Best for: Video editing, 3D rendering, streaming, creative applications
	/// Update frequency: Monthly with thorough QA testing
	/// </summary>
	Studio,

	/// <summary>
	/// Workstation Drivers - Maximum stability and certification for professional workloads
	/// Best for: CAD, engineering, scientific computing, professional workstations
	/// Update frequency: Quarterly with extensive validation and ISV certification
	/// </summary>
	Workstation
}

/// <summary>
/// Extension methods for DriverBranch enum
/// </summary>
public static class DriverBranchExtensions
{
	/// <summary>
	/// Gets the display name for the driver branch
	/// </summary>
	public static string GetDisplayName(this DriverBranch branch) => branch switch
	{
		DriverBranch.GameReady => "Game Ready",
		DriverBranch.Studio => "Studio",
		DriverBranch.Workstation => "Workstation",
		DriverBranch.Unknown => "Unknown",
		_ => branch.ToString()
	};

	/// <summary>
	/// Gets the recommended driver branch for a device type
	/// </summary>
	public static DriverBranch GetRecommendedBranch(this DeviceType deviceType) => deviceType switch
	{
		DeviceType.GeForce => DriverBranch.GameReady,
		DeviceType.Quadro => DriverBranch.Workstation,  // RTX/Quadro professional cards use Workstation drivers for maximum stability
		DeviceType.Tesla => DriverBranch.Workstation,   // Data center cards use Workstation drivers
		DeviceType.Unknown => DriverBranch.Unknown,
		_ => DriverBranch.Unknown
	};

	/// <summary>
	/// Gets the NVIDIA API driver type parameter for the branch
	/// </summary>
	public static string GetApiParameter(this DriverBranch branch) => branch switch
	{
		DriverBranch.GameReady => "DCH_GAME_READY",
		DriverBranch.Studio => "DCH_STUDIO",
		DriverBranch.Workstation => "DCH_WORKSTATION",
		DriverBranch.Unknown => "DCH", // Default DCH drivers
		_ => "DCH"
	};

	/// <summary>
	/// Parses a string to a DriverBranch enum
	/// </summary>
	public static DriverBranch ParseBranch(string? branchText) => branchText?.ToLowerInvariant().Trim() switch
	{
		"game" or "gaming" or "game-ready" or "gameready" or "grd" => DriverBranch.GameReady,
		"studio" or "creator" or "creative" or "sd" => DriverBranch.Studio,
		"workstation" or "work" or "professional" or "pro" or "ws" => DriverBranch.Workstation,
		_ => DriverBranch.Unknown
	};
}
