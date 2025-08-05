namespace NvidiaGet.Core.Models;

/// <summary>
/// Represents the progress of a download operation
/// </summary>
public record DownloadProgress
{
	/// <summary>
	/// Number of bytes downloaded
	/// </summary>
	public long BytesDownloaded { get; init; }

	/// <summary>
	/// Total number of bytes to download
	/// </summary>
	public long TotalBytes { get; init; }

	/// <summary>
	/// Download progress as a percentage (0-100)
	/// </summary>
	public double PercentageComplete => TotalBytes > 0 ? (double)BytesDownloaded / TotalBytes * 100 : 0;

	/// <summary>
	/// Current download speed in bytes per second
	/// </summary>
	public long BytesPerSecond { get; init; }

	/// <summary>
	/// Estimated time remaining
	/// </summary>
	public TimeSpan? EstimatedTimeRemaining { get; init; }

	/// <summary>
	/// Whether the download is complete
	/// </summary>
	public bool IsComplete => BytesDownloaded >= TotalBytes && TotalBytes > 0;
}
