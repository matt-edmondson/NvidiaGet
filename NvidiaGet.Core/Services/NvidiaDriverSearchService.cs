namespace NvidiaGet.Core.Services;
using System.Text.Json;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for searching NVIDIA drivers using NVIDIA's web API
/// </summary>
public class NvidiaDriverSearchService : IDriverSearchService
{
	private readonly HttpClient _httpClient;
	private readonly JsonSerializerOptions _jsonOptions;

	// NVIDIA's driver search endpoints
	private const string DriverApiBaseUrl = "https://gfwsl.geforce.com/services_toolkit/services/com/nvidia/services/AjaxDriverService.php";
	private const string DownloadBaseUrl = "https://international.download.nvidia.com/Windows";

	public NvidiaDriverSearchService(HttpClient httpClient)
	{
		_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
		_jsonOptions = new JsonSerializerOptions
		{
			PropertyNameCaseInsensitive = true,
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase
		};

		// Set user agent to avoid being blocked
		_httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(
			"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/119.0.0.0 Safari/537.36");
	}

	/// <inheritdoc />
	public async Task<DriverInfo?> FindLatestDriverAsync(GpuDevice device, CancellationToken cancellationToken = default)
	{
		var recommendedBranch = device.DeviceType.GetRecommendedBranch();
		var drivers = await SearchDriversAsync(device, false, recommendedBranch, cancellationToken);
		return drivers.FirstOrDefault();
	}

	/// <summary>
	/// Finds the latest driver for a specific device and driver branch
	/// </summary>
	public async Task<DriverInfo?> FindLatestDriverAsync(GpuDevice device, DriverBranch branch, CancellationToken cancellationToken = default)
	{
		var drivers = await SearchDriversAsync(device, false, branch, cancellationToken);
		return drivers.FirstOrDefault();
	}

	/// <inheritdoc />
	public async Task<IReadOnlyList<DriverInfo>> SearchDriversAsync(
		GpuDevice device,
		bool includePreRelease = false,
		CancellationToken cancellationToken = default)
	{
		var recommendedBranch = device.DeviceType.GetRecommendedBranch();
		return await SearchDriversAsync(device, includePreRelease, recommendedBranch, cancellationToken);
	}

	/// <summary>
	/// Searches for drivers for a specific device with driver branch selection
	/// </summary>
	public async Task<IReadOnlyList<DriverInfo>> SearchDriversAsync(
		GpuDevice device,
		bool includePreRelease = false,
		DriverBranch branch = DriverBranch.Unknown,
		CancellationToken cancellationToken = default)
	{
		try
		{
			// Use recommended branch if none specified
			if (branch == DriverBranch.Unknown)
			{
				branch = device.DeviceType.GetRecommendedBranch();
			}

			var searchParams = BuildSearchParameters(device, includePreRelease, branch);
			var response = await _httpClient.PostAsync(DriverApiBaseUrl, searchParams, cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				return Array.Empty<DriverInfo>();
			}

			var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
			var driverData = await ParseDriverResponse(jsonResponse, device, branch, cancellationToken);

			return driverData.OrderByDescending(d => d.ReleaseDate).ToList().AsReadOnly();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Log error but don't throw
			Console.WriteLine($"Error searching drivers: {ex.Message}");
			return Array.Empty<DriverInfo>();
		}
	}

	private static FormUrlEncodedContent BuildSearchParameters(GpuDevice device, bool includePreRelease, DriverBranch branch)
	{
		var osId = GetOperatingSystemId();
		var languageId = "1"; // English
		var productSeriesId = GetProductSeriesId(device.DeviceType);
		var productId = GetProductId(device.DeviceName);
		var driverTypeId = includePreRelease ? "0" : "1"; // 0 = All, 1 = WHQL only
		var driverBranchParam = GetDriverBranchParameter(branch);

		var parameters = new Dictionary<string, string>
		{
			["func"] = "DriverManualLookup",
			["psid"] = productSeriesId,
			["pfid"] = productId,
			["osID"] = osId,
			["languageCode"] = languageId,
			["beta"] = includePreRelease ? "1" : "0",
			["isWHQL"] = driverTypeId,
			["dltype"] = "-1", // All download types
			["dch"] = "1", // DCH drivers
			["sort1"] = "0", // Sort by date
			["numberOfResults"] = "10"
			// TODO: Add proper driver branch selection once API parameters are verified
			// ["driverType"] = driverBranchParam // Driver branch selection
		};

		return new FormUrlEncodedContent(parameters);
	}

	private async Task<List<DriverInfo>> ParseDriverResponse(string jsonResponse, GpuDevice device, DriverBranch requestedBranch, CancellationToken cancellationToken)
	{
		var drivers = new List<DriverInfo>();

		try
		{
			using var document = JsonDocument.Parse(jsonResponse);

			if (!document.RootElement.TryGetProperty("IDS", out var idsElement))
			{
				return drivers;
			}

			// Check for API success/error response
			if (document.RootElement.TryGetProperty("Success", out var successElement) &&
			    successElement.GetString() == "0")
			{
				// API returned an error - likely no drivers found for the specified parameters
				return drivers;
			}

			foreach (var driverElement in idsElement.EnumerateArray())
			{
				var driver = await ParseSingleDriver(driverElement, device, requestedBranch, cancellationToken);
				if (driver != null)
				{
					drivers.Add(driver);
				}
			}
		}
		catch (JsonException ex)
		{
			Console.WriteLine($"Error parsing driver JSON: {ex.Message}");
		}

		return drivers;
	}

	private static async Task<DriverInfo?> ParseSingleDriver(JsonElement driverElement, GpuDevice device, DriverBranch requestedBranch, CancellationToken cancellationToken)
	{
		await Task.Yield();
		cancellationToken.ThrowIfCancellationRequested();

		try
		{
			if (!driverElement.TryGetProperty("downloadInfo", out var downloadInfo))
				return null;

			// Check if this is an error response
			if (downloadInfo.TryGetProperty("Success", out var successElement) &&
			    successElement.GetString() == "0")
			{
				return null; // Skip error responses
			}

			var version = GetJsonString(driverElement, "driverVersion") ?? "Unknown";
			var releaseDateStr = GetJsonString(driverElement, "releaseDate");
			var fileName = GetJsonString(downloadInfo, "fileName") ?? $"nvidia-driver-{version}.exe";
			var downloadUrl = GetJsonString(downloadInfo, "downloadURL");
			var fileSizeStr = GetJsonString(downloadInfo, "fileSize");
			var isWhql = GetJsonString(driverElement, "isWHQL") == "1";
			var releaseNotes = GetJsonString(driverElement, "releaseNotes");

			if (string.IsNullOrEmpty(downloadUrl))
			{
				// Fallback to constructing download URL
				downloadUrl = $"{DownloadBaseUrl}/{fileName}";
			}

			var releaseDate = DateTime.TryParse(releaseDateStr, out var date) ? date : DateTime.MinValue;
			var fileSize = long.TryParse(fileSizeStr, out var size) ? size : 0;

			// Detect driver branch from filename/description
			var detectedBranch = DetectDriverBranch(fileName, releaseNotes, requestedBranch);

			return new DriverInfo
			{
				Version = version,
				ReleaseDate = releaseDate,
				DownloadUrl = downloadUrl,
				FileName = fileName,
				FileSizeBytes = fileSize,
				IsWhqlCertified = isWhql,
				ReleaseNotes = releaseNotes,
				SupportedOperatingSystems = ["Windows 10", "Windows 11"],
				SupportedDeviceTypes = [device.DeviceType],
				Branch = detectedBranch
			};
		}
		catch
		{
			return null;
		}
	}

	private static string? GetJsonString(JsonElement element, string propertyName)
	{
		return element.TryGetProperty(propertyName, out var property) &&
			   property.ValueKind == JsonValueKind.String
			? property.GetString()
			: null;
	}

	private static string GetOperatingSystemId()
	{
		// Windows 10/11 x64
		return Environment.Is64BitOperatingSystem ? "57" : "56";
	}

	private static string GetProductSeriesId(DeviceType deviceType)
	{
		return deviceType switch
		{
			DeviceType.GeForce => "1", // GeForce
			DeviceType.Quadro => "4",  // RTX Professional/Studio series (trying 4 instead of 3)
			DeviceType.Tesla => "5",   // Tesla
			_ => "1" // Default to GeForce
		};
	}

	private static string GetProductId(string deviceName)
	{
		// This is a simplified mapping - in a real implementation,
		// you'd need a comprehensive database of device name to product ID mappings
		var lowerName = deviceName.ToLowerInvariant();

		// RTX A-series Professional (Quadro) - trying different IDs
		if (lowerName.Contains("rtx a6000")) return "836";
		if (lowerName.Contains("rtx a5000")) return "835";
		if (lowerName.Contains("rtx a4000")) return "834";
		if (lowerName.Contains("rtx a2000")) return ""; // Let API auto-detect for now
		if (lowerName.Contains("rtx a1000")) return "832";

		// RTX 40 series (Gaming)
		if (lowerName.Contains("rtx 4090")) return "922";
		if (lowerName.Contains("rtx 4080")) return "921";
		if (lowerName.Contains("rtx 4070")) return "920";
		if (lowerName.Contains("rtx 4060")) return "919";

		// RTX 30 series (Gaming)
		if (lowerName.Contains("rtx 3090")) return "918";
		if (lowerName.Contains("rtx 3080")) return "917";
		if (lowerName.Contains("rtx 3070")) return "916";
		if (lowerName.Contains("rtx 3060")) return "915";

		// GTX 16 series
		if (lowerName.Contains("gtx 1660")) return "914";
		if (lowerName.Contains("gtx 1650")) return "913";

		// RTX 20 series
		if (lowerName.Contains("rtx 2080")) return "912";
		if (lowerName.Contains("rtx 2070")) return "911";
		if (lowerName.Contains("rtx 2060")) return "910";

		// For unmapped devices, return empty string to let API auto-detect
		return ""; // Let NVIDIA API auto-determine rather than sending invalid "0"
	}

	/// <summary>
	/// Gets the NVIDIA API parameter for the driver branch
	/// </summary>
	private static string GetDriverBranchParameter(DriverBranch branch) => branch switch
	{
		DriverBranch.GameReady => "0",    // Game Ready drivers
		DriverBranch.Studio => "1",       // Studio drivers
		DriverBranch.Workstation => "4",  // Workstation drivers
		DriverBranch.Unknown => "-1",     // All driver types
		_ => "-1"
	};

	/// <summary>
	/// Detects the driver branch from filename and release notes
	/// </summary>
	private static DriverBranch DetectDriverBranch(string? fileName, string? releaseNotes, DriverBranch requestedBranch)
	{
		// If we requested a specific branch, use it as the detected branch
		if (requestedBranch != DriverBranch.Unknown)
		{
			return requestedBranch;
		}

		var content = $"{fileName} {releaseNotes}".ToLowerInvariant();

		// Check for Studio driver indicators
		if (content.Contains("studio") || content.Contains("creator") || content.Contains("creative"))
		{
			return DriverBranch.Studio;
		}

		// Check for Game Ready driver indicators
		if (content.Contains("game ready") || content.Contains("grd") || content.Contains("gaming"))
		{
			return DriverBranch.GameReady;
		}

		// Check for Workstation driver indicators
		if (content.Contains("workstation") || content.Contains("quadro") || content.Contains("professional"))
		{
			return DriverBranch.Workstation;
		}

		// Default based on common patterns in filenames
		if (content.Contains("win10") || content.Contains("win11"))
		{
			// Most consumer drivers default to Game Ready
			return DriverBranch.GameReady;
		}

		return DriverBranch.Unknown;
	}
}
