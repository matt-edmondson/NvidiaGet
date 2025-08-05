namespace NvidiaGet.Core.Tests.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Moq.Protected;
using NvidiaGet.Core.Models;
using NvidiaGet.Core.Services;
using System.Net;

[TestClass]
public class DriverDownloadServiceTests
{
	private Mock<HttpMessageHandler> _mockHttpHandler = null!;
	private HttpClient _httpClient = null!;
	private DriverDownloadService _service = null!;
	private string _tempDirectory = null!;

	[TestInitialize]
	public void Setup()
	{
		_mockHttpHandler = new Mock<HttpMessageHandler>();
		_httpClient = new HttpClient(_mockHttpHandler.Object);
		_service = new DriverDownloadService(_httpClient);
		_tempDirectory = Path.Combine(Path.GetTempPath(), "NvidiaGetTests", Guid.NewGuid().ToString());
		Directory.CreateDirectory(_tempDirectory);
	}

	[TestCleanup]
	public void Cleanup()
	{
		_httpClient?.Dispose();

		if (Directory.Exists(_tempDirectory))
		{
			Directory.Delete(_tempDirectory, true);
		}
	}

	[TestMethod]
	[ExpectedException(typeof(ArgumentNullException))]
	public void Constructor_ShouldThrowArgumentNullException_WhenHttpClientIsNull()
	{
		// Act & Assert
		new DriverDownloadService(null!);
	}

	[TestMethod]
	[ExpectedException(typeof(ArgumentNullException))]
	public async Task DownloadDriverAsync_ShouldThrowArgumentNullException_WhenDriverInfoIsNull()
	{
		// Act & Assert
		await _service.DownloadDriverAsync(null!, _tempDirectory);
	}

	[TestMethod]
	[ExpectedException(typeof(ArgumentException))]
	public async Task DownloadDriverAsync_ShouldThrowArgumentException_WhenDownloadPathIsEmpty()
	{
		// Arrange
		var driverInfo = CreateTestDriverInfo();

		// Act & Assert
		await _service.DownloadDriverAsync(driverInfo, string.Empty);
	}

	[TestMethod]
	public async Task DownloadDriverAsync_ShouldCreateDirectoryIfNotExists()
	{
		// Arrange
		var driverInfo = CreateTestDriverInfo();
		var nonExistentPath = Path.Combine(_tempDirectory, "subdir");

		SetupMockHttpResponse("fake driver content");

		// Act
		await _service.DownloadDriverAsync(driverInfo, nonExistentPath);

		// Assert
		Assert.IsTrue(Directory.Exists(nonExistentPath));
		var expectedFilePath = Path.Combine(nonExistentPath, driverInfo.FileName);
		Assert.IsTrue(File.Exists(expectedFilePath));
	}

	[TestMethod]
	public async Task DownloadDriverAsync_ShouldReportProgress()
	{
		// Arrange
		var driverInfo = CreateTestDriverInfo();
		var progressReports = new List<DownloadProgress>();
		var progress = new Progress<DownloadProgress>(progressReports.Add);

		SetupMockHttpResponse("test content for progress reporting");

		// Act
		await _service.DownloadDriverAsync(driverInfo, _tempDirectory, progress);

		// Assert
		Assert.IsTrue(progressReports.Count > 0);
		Assert.IsTrue(progressReports.Any(p => p.IsComplete));
	}

	[TestMethod]
	public async Task VerifyDownloadAsync_ShouldReturnFalse_WhenFileDoesNotExist()
	{
		// Arrange
		var nonExistentFile = Path.Combine(_tempDirectory, "nonexistent.exe");

		// Act
		var result = await _service.VerifyDownloadAsync(nonExistentFile);

		// Assert
		Assert.IsFalse(result);
	}

	[TestMethod]
	public async Task VerifyDownloadAsync_ShouldReturnFalse_WhenFileIsEmpty()
	{
		// Arrange
		var emptyFile = Path.Combine(_tempDirectory, "empty.exe");
		File.WriteAllText(emptyFile, string.Empty);

		// Act
		var result = await _service.VerifyDownloadAsync(emptyFile);

		// Assert
		Assert.IsFalse(result);
	}

	[TestMethod]
	public async Task VerifyDownloadAsync_ShouldReturnTrue_WhenFileIsValidExecutable()
	{
		// Arrange
		var validExeFile = Path.Combine(_tempDirectory, "valid.exe");
		// Write DOS header signature "MZ"
		File.WriteAllBytes(validExeFile, [0x4D, 0x5A, 0x00, 0x00]);

		// Act
		var result = await _service.VerifyDownloadAsync(validExeFile);

		// Assert
		Assert.IsTrue(result);
	}

	[TestMethod]
	public async Task CalculateFileHashAsync_ShouldReturnConsistentHash()
	{
		// Arrange
		var testFile = Path.Combine(_tempDirectory, "test.txt");
		var content = "test content for hash calculation";
		File.WriteAllText(testFile, content);

		// Act
		var hash1 = await _service.CalculateFileHashAsync(testFile);
		var hash2 = await _service.CalculateFileHashAsync(testFile);

		// Assert
		Assert.AreEqual(hash1, hash2);
		Assert.IsFalse(string.IsNullOrEmpty(hash1));
		Assert.AreEqual(64, hash1.Length); // SHA256 hash length in hex
	}

	[TestMethod]
	public void GetFileSize_ShouldReturnCorrectSize()
	{
		// Arrange
		var testFile = Path.Combine(_tempDirectory, "size_test.txt");
		var content = "1234567890";
		File.WriteAllText(testFile, content);

		// Act
		var size = _service.GetFileSize(testFile);

		// Assert
		Assert.AreEqual(content.Length, size);
	}

	[TestMethod]
	public void GetFileSize_ShouldReturnZero_WhenFileDoesNotExist()
	{
		// Arrange
		var nonExistentFile = Path.Combine(_tempDirectory, "nonexistent.txt");

		// Act
		var size = _service.GetFileSize(nonExistentFile);

		// Assert
		Assert.AreEqual(0, size);
	}

	private static DriverInfo CreateTestDriverInfo()
	{
		return new DriverInfo
		{
			Version = "537.13",
			ReleaseDate = DateTime.Now,
			DownloadUrl = "https://example.com/driver.exe",
			FileName = "test-driver.exe",
			FileSizeBytes = 1024
		};
	}

	private void SetupMockHttpResponse(string content)
	{
		var response = new HttpResponseMessage(HttpStatusCode.OK)
		{
			Content = new StringContent(content)
		};
		response.Content.Headers.ContentLength = content.Length;

		_mockHttpHandler.Protected()
			.Setup<Task<HttpResponseMessage>>(
				"SendAsync",
				ItExpr.IsAny<HttpRequestMessage>(),
				ItExpr.IsAny<CancellationToken>())
			.ReturnsAsync(response);
	}
}
