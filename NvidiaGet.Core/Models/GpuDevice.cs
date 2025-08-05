namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents a detected NVIDIA GPU device
/// </summary>
public record GpuDevice
{
	/// <summary>
	/// The device name as reported by the system
	/// </summary>
	public required string DeviceName { get; init; }

	/// <summary>
	/// The PCI device ID
	/// </summary>
	public required string DeviceId { get; init; }

	/// <summary>
	/// The type of NVIDIA device
	/// </summary>
	public required DeviceType DeviceType { get; init; }

	/// <summary>
	/// The form factor (desktop/laptop)
	/// </summary>
	public required FormFactor FormFactor { get; init; }

	/// <summary>
	/// The current driver version if installed
	/// </summary>
	public string? CurrentDriverVersion { get; init; }

	/// <summary>
	/// Whether the device is currently supported for driver updates
	/// </summary>
	public bool IsSupported { get; init; } = true;
}
