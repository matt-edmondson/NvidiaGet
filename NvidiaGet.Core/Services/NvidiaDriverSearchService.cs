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
		var drivers = await SearchDriversAsync(device, false, cancellationToken);
		return drivers.FirstOrDefault();
	}

	/// <inheritdoc />
	public async Task<IReadOnlyList<DriverInfo>> SearchDriversAsync(
		GpuDevice device,
		bool includePreRelease = false,
		CancellationToken cancellationToken = default)
	{
		try
		{
			var searchParams = BuildSearchParameters(device, includePreRelease);
			var response = await _httpClient.PostAsync(DriverApiBaseUrl, searchParams, cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				return Array.Empty<DriverInfo>();
			}

			var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
			var driverData = await ParseDriverResponse(jsonResponse, device, cancellationToken);

			return driverData.OrderByDescending(d => d.ReleaseDate).ToList().AsReadOnly();
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Log error but don't throw
			Console.WriteLine($"Error searching drivers: {ex.Message}");
			return Array.Empty<DriverInfo>();
		}
	}

	private static FormUrlEncodedContent BuildSearchParameters(GpuDevice device, bool includePreRelease)
	{
		var osId = GetOperatingSystemId();
		var languageId = "1"; // English
		var productSeriesId = GetProductSeriesId(device.DeviceType);
		var productId = GetProductId(device.DeviceName);
		var driverTypeId = includePreRelease ? "0" : "1"; // 0 = All, 1 = WHQL only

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
		};

		return new FormUrlEncodedContent(parameters);
	}

	private async Task<List<DriverInfo>> ParseDriverResponse(string jsonResponse, GpuDevice device, CancellationToken cancellationToken)
	{
		var drivers = new List<DriverInfo>();

		try
		{
			using var document = JsonDocument.Parse(jsonResponse);

			if (!document.RootElement.TryGetProperty("IDS", out var idsElement) ||
				!idsElement.TryGetProperty("IDS", out var driversArray))
			{
				return drivers;
			}

			foreach (var driverElement in driversArray.EnumerateArray())
			{
				var driver = await ParseSingleDriver(driverElement, device, cancellationToken);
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

	private static async Task<DriverInfo?> ParseSingleDriver(JsonElement driverElement, GpuDevice device, CancellationToken cancellationToken)
	{
		await Task.Yield();
		cancellationToken.ThrowIfCancellationRequested();

		try
		{
			if (!driverElement.TryGetProperty("downloadInfo", out var downloadInfo))
				return null;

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
				SupportedDeviceTypes = [device.DeviceType]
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
			DeviceType.Quadro => "3",  // Quadro/RTX Professional
			DeviceType.Tesla => "5",   // Tesla
			_ => "1" // Default to GeForce
		};
	}

	private static string GetProductId(string deviceName)
	{
		// This is a simplified mapping - in a real implementation,
		// you'd need a comprehensive database of device name to product ID mappings
		var lowerName = deviceName.ToLowerInvariant();

		// RTX 40 series
		if (lowerName.Contains("rtx 4090")) return "922";
		if (lowerName.Contains("rtx 4080")) return "921";
		if (lowerName.Contains("rtx 4070")) return "920";
		if (lowerName.Contains("rtx 4060")) return "919";

		// RTX 30 series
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

		// Default - this should be expanded with a comprehensive mapping
		return "0"; // Let NVIDIA API determine
	}
}
