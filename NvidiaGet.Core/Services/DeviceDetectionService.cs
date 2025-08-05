namespace NvidiaGet.Core.Services;
using System.Management;
using System.Runtime.InteropServices;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for detecting NVIDIA GPU devices using Windows Management Instrumentation (WMI)
/// </summary>
public class DeviceDetectionService : IDeviceDetectionService
{
	private static readonly Dictionary<string, DeviceType> DeviceTypeMapping = new(StringComparer.OrdinalIgnoreCase)
	{
        // Quadro/Professional series (CHECK THESE FIRST - more specific patterns)
        { "quadro", DeviceType.Quadro },
		{ "rtx a", DeviceType.Quadro },        // RTX A-series (A2000, A4000, A5000, A6000)
		{ "rtx ada", DeviceType.Quadro },      // RTX Ada generation
		{ "a10", DeviceType.Quadro },          // A10, A40 professional cards
		{ "a16", DeviceType.Quadro },
		{ "a40", DeviceType.Quadro },
		{ "a100", DeviceType.Quadro },         // A100 professional
		{ "a800", DeviceType.Quadro },         // A800 professional
		{ "l4", DeviceType.Quadro },           // L4, L40 professional
		{ "l40", DeviceType.Quadro },

        // Tesla/Data Center series (CHECK BEFORE GeForce RTX)
        { "tesla", DeviceType.Tesla },
		{ "v100", DeviceType.Tesla },
		{ "p100", DeviceType.Tesla },
		{ "k80", DeviceType.Tesla },
		{ "h100", DeviceType.Tesla },          // H100 data center

        // GeForce series (CHECK LAST - most general patterns)
        { "geforce", DeviceType.GeForce },
		{ "gtx", DeviceType.GeForce },
		{ "geforce rtx", DeviceType.GeForce }, // Gaming RTX cards (RTX 3060, 4080, etc.)
		{ "rtx 10", DeviceType.GeForce },      // RTX 1060 (if exists)
		{ "rtx 20", DeviceType.GeForce },      // RTX 2060, 2070, 2080, 2080 Ti
		{ "rtx 30", DeviceType.GeForce },      // RTX 3060, 3070, 3080, 3090
		{ "rtx 40", DeviceType.GeForce },      // RTX 4060, 4070, 4080, 4090
		{ "rtx 50", DeviceType.GeForce },      // Future RTX 5000 series
	};

	/// <inheritdoc />
	public async Task<IReadOnlyList<GpuDevice>> DetectDevicesAsync(CancellationToken cancellationToken = default)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			Console.WriteLine("NVIDIA device detection is only supported on Windows.");
			return Array.Empty<GpuDevice>().AsReadOnly();
		}

		var devices = new List<GpuDevice>();
		var formFactor = await DetectFormFactorAsync(cancellationToken);

		try
		{
			using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController WHERE Name LIKE '%NVIDIA%'");
			using var collection = searcher.Get();

			foreach (ManagementObject obj in collection)
			{
				cancellationToken.ThrowIfCancellationRequested();

				var device = CreateGpuDevice(obj, formFactor);
				if (device != null)
				{
					devices.Add(device);
				}
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Log error but don't throw - return empty list
			// In a real implementation, we'd use a logger here
			Console.WriteLine($"Error detecting devices: {ex.Message}");
		}

		return devices.AsReadOnly();
	}

	/// <inheritdoc />
	public async Task<FormFactor> DetectFormFactorAsync(CancellationToken cancellationToken = default)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return FormFactor.Unknown;
		}

		await Task.Yield(); // Make method truly async

		try
		{
			// Check system enclosure type
			using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_SystemEnclosure");
			using var collection = searcher.Get();

			foreach (ManagementObject obj in collection)
			{
				cancellationToken.ThrowIfCancellationRequested();

				if (obj["ChassisTypes"] is ushort[] chassisTypes)
				{
					foreach (var chassisType in chassisTypes)
					{
						// Chassis types for laptops: 8, 9, 10, 14
						// Chassis types for desktops: 3, 4, 5, 6, 7, 15, 16
						return chassisType switch
						{
							8 or 9 or 10 or 14 => FormFactor.Laptop,
							3 or 4 or 5 or 6 or 7 or 15 or 16 => FormFactor.Desktop,
							_ => FormFactor.Unknown
						};
					}
				}
			}
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Log error but don't throw
			Console.WriteLine($"Error detecting form factor: {ex.Message}");
		}

		return FormFactor.Unknown;
	}

	private static GpuDevice? CreateGpuDevice(ManagementObject obj, FormFactor formFactor)
	{
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			return null;
		}

		try
		{
			var name = obj["Name"]?.ToString();
			var deviceId = obj["PNPDeviceID"]?.ToString();
			var driverVersion = obj["DriverVersion"]?.ToString();

			if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(deviceId))
			{
				return null;
			}

			var deviceType = DetermineDeviceType(name);
			var cleanDeviceId = ExtractDeviceId(deviceId);

			return new GpuDevice
			{
				DeviceName = name,
				DeviceId = cleanDeviceId,
				DeviceType = deviceType,
				FormFactor = formFactor,
				CurrentDriverVersion = driverVersion,
				IsSupported = IsDeviceSupported(name)
			};
		}
		catch
		{
			return null;
		}
	}

	private static DeviceType DetermineDeviceType(string deviceName)
	{
		var lowerName = deviceName.ToLowerInvariant();

		foreach (var mapping in DeviceTypeMapping)
		{
			if (lowerName.Contains(mapping.Key))
			{
				return mapping.Value;
			}
		}

		return DeviceType.Unknown;
	}

	private static string ExtractDeviceId(string pnpDeviceId)
	{
		// Extract device ID from PNP string like "PCI\VEN_10DE&DEV_1B83&SUBSYS_..."
		// We want just the VEN_10DE&DEV_1B83 part
		try
		{
			var parts = pnpDeviceId.Split('\\');
			if (parts.Length > 1)
			{
				var devicePart = parts[1];
				var endIndex = devicePart.IndexOf('&', devicePart.IndexOf("DEV_") + 4);
				return endIndex > 0 ? devicePart[..endIndex] : devicePart;
			}
		}
		catch
		{
			// Fall back to original string
		}

		return pnpDeviceId;
	}

	private static bool IsDeviceSupported(string deviceName)
	{
		// Basic check for very old devices that might not be supported
		var lowerName = deviceName.ToLowerInvariant();

		// Generally unsupported very old series
		string[] unsupportedKeywords = ["geforce 6", "geforce 7", "geforce 8", "geforce 9", "gt 6", "gt 7"];

		return !unsupportedKeywords.Any(lowerName.Contains);
	}
}
