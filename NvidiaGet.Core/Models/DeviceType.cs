namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents the type of NVIDIA device
/// </summary>
public enum DeviceType
{
	/// <summary>
	/// GeForce gaming graphics cards
	/// </summary>
	GeForce,

	/// <summary>
	/// RTX/Quadro professional graphics cards
	/// </summary>
	Quadro,

	/// <summary>
	/// Tesla data center graphics cards
	/// </summary>
	Tesla,

	/// <summary>
	/// Unknown or unsupported device type
	/// </summary>
	Unknown
}
