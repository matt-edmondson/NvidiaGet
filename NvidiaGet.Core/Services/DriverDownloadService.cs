namespace NvidiaGet.Core.Services;
using System.Security.Cryptography;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;

/// <summary>
/// Service for downloading NVIDIA drivers with progress reporting and verification
/// </summary>
public class DriverDownloadService : IDriverDownloadService
{
	private readonly HttpClient _httpClient;
	private const int BufferSize = 8192;

	public DriverDownloadService(HttpClient httpClient)
	{
		_httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));

		// Set reasonable timeout for large downloads
		_httpClient.Timeout = TimeSpan.FromMinutes(30);
	}

	/// <inheritdoc />
	public async Task<string> DownloadDriverAsync(
		DriverInfo driverInfo,
		string downloadPath,
		IProgress<DownloadProgress>? progress = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(driverInfo);
		ArgumentException.ThrowIfNullOrEmpty(downloadPath);

		// Ensure download directory exists
		Directory.CreateDirectory(downloadPath);

		var filePath = Path.Combine(downloadPath, driverInfo.FileName);

		try
		{
			using var response = await _httpClient.GetAsync(driverInfo.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
			response.EnsureSuccessStatusCode();

			var totalBytes = response.Content.Headers.ContentLength ?? driverInfo.FileSizeBytes;
			var downloadedBytes = 0L;
			var stopwatch = System.Diagnostics.Stopwatch.StartNew();
			var lastReportTime = DateTime.UtcNow;
			var lastReportedBytes = 0L;

			using var contentStream = await response.Content.ReadAsStreamAsync(cancellationToken);
			using var fileStream = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.None, BufferSize, true);

			var buffer = new byte[BufferSize];
			int bytesRead;

			while ((bytesRead = await contentStream.ReadAsync(buffer, cancellationToken)) > 0)
			{
				cancellationToken.ThrowIfCancellationRequested();

				await fileStream.WriteAsync(buffer.AsMemory(0, bytesRead), cancellationToken);
				downloadedBytes += bytesRead;

				// Report progress every 500ms or when complete
				var now = DateTime.UtcNow;
				if ((now - lastReportTime).TotalMilliseconds >= 500 || downloadedBytes >= totalBytes)
				{
					var bytesPerSecond = CalculateBytesPerSecond(downloadedBytes, lastReportedBytes, now, lastReportTime);
					var estimatedTimeRemaining = CalculateEstimatedTimeRemaining(totalBytes, downloadedBytes, bytesPerSecond);

					var progressInfo = new DownloadProgress
					{
						BytesDownloaded = downloadedBytes,
						TotalBytes = totalBytes,
						BytesPerSecond = bytesPerSecond,
						EstimatedTimeRemaining = estimatedTimeRemaining
					};

					progress?.Report(progressInfo);

					lastReportTime = now;
					lastReportedBytes = downloadedBytes;
				}
			}

			await fileStream.FlushAsync(cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			// Clean up partial download
			if (File.Exists(filePath))
			{
				try
				{
					File.Delete(filePath);
				}
				catch
				{
					// Ignore cleanup errors
				}
			}

			throw new InvalidOperationException($"Failed to download driver: {ex.Message}", ex);
		}

		return filePath;
	}

	/// <inheritdoc />
	public async Task<bool> VerifyDownloadAsync(string filePath, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrEmpty(filePath);

		if (!File.Exists(filePath))
		{
			return false;
		}

		try
		{
			// Basic verification: check if file is not empty and has reasonable size
			var fileInfo = new FileInfo(filePath);
			if (fileInfo.Length == 0)
			{
				return false;
			}

			// Check if it's a valid executable file
			return await IsValidExecutableAsync(filePath, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			Console.WriteLine($"Error verifying download: {ex.Message}");
			return false;
		}
	}

	private static long CalculateBytesPerSecond(long currentBytes, long lastBytes, DateTime currentTime, DateTime lastTime)
	{
		var timeDelta = (currentTime - lastTime).TotalSeconds;
		if (timeDelta <= 0) return 0;

		var bytesDelta = currentBytes - lastBytes;
		return (long)(bytesDelta / timeDelta);
	}

	private static TimeSpan? CalculateEstimatedTimeRemaining(long totalBytes, long downloadedBytes, long bytesPerSecond)
	{
		if (bytesPerSecond <= 0 || downloadedBytes >= totalBytes)
		{
			return null;
		}

		var remainingBytes = totalBytes - downloadedBytes;
		var remainingSeconds = remainingBytes / (double)bytesPerSecond;

		return TimeSpan.FromSeconds(remainingSeconds);
	}

	private static async Task<bool> IsValidExecutableAsync(string filePath, CancellationToken cancellationToken)
	{
		try
		{
			using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
			var buffer = new byte[2];
			var bytesRead = await fileStream.ReadAsync(buffer, cancellationToken);

			// Check for DOS header signature "MZ"
			return bytesRead == 2 && buffer[0] == 0x4D && buffer[1] == 0x5A;
		}
		catch
		{
			return false;
		}
	}

	/// <summary>
	/// Calculates the SHA256 hash of a file for integrity verification
	/// </summary>
	/// <param name="filePath">Path to the file</param>
	/// <param name="cancellationToken">Cancellation token</param>
	/// <returns>The SHA256 hash as a hexadecimal string</returns>
	public async Task<string> CalculateFileHashAsync(string filePath, CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrEmpty(filePath);

		using var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);
		using var sha256 = SHA256.Create();

		var hashBytes = await sha256.ComputeHashAsync(fileStream, cancellationToken);
		return Convert.ToHexString(hashBytes).ToLowerInvariant();
	}

	/// <summary>
	/// Gets the size of a file in bytes
	/// </summary>
	/// <param name="filePath">Path to the file</param>
	/// <returns>File size in bytes</returns>
	public long GetFileSize(string filePath)
	{
		ArgumentException.ThrowIfNullOrEmpty(filePath);

		if (!File.Exists(filePath))
		{
			return 0;
		}

		var fileInfo = new FileInfo(filePath);
		return fileInfo.Length;
	}
}
