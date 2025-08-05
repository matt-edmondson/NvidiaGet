namespace NvidiaGet.Core.Tests.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Models;
using NvidiaGet.Core.Services;

[TestClass]
public class NvidiaDriverManagerTests
{
	private Mock<IDeviceDetectionService> _mockDeviceDetection = null!;
	private Mock<IDriverSearchService> _mockDriverSearch = null!;
	private Mock<IDriverDownloadService> _mockDownloadService = null!;
	private Mock<IDriverInstallationService> _mockInstallationService = null!;
	private NvidiaDriverManager _manager = null!;

	[TestInitialize]
	public void Setup()
	{
		_mockDeviceDetection = new Mock<IDeviceDetectionService>();
		_mockDriverSearch = new Mock<IDriverSearchService>();
		_mockDownloadService = new Mock<IDriverDownloadService>();
		_mockInstallationService = new Mock<IDriverInstallationService>();

		_manager = new NvidiaDriverManager(
			_mockDeviceDetection.Object,
			_mockDriverSearch.Object,
			_mockDownloadService.Object,
			_mockInstallationService.Object);
	}

	[TestMethod]
	[ExpectedException(typeof(ArgumentNullException))]
	public void Constructor_ShouldThrowArgumentNullException_WhenDeviceDetectionServiceIsNull()
	{
		// Act & Assert
		new NvidiaDriverManager(null!, _mockDriverSearch.Object, _mockDownloadService.Object, _mockInstallationService.Object);
	}

	[TestMethod]
	[ExpectedException(typeof(ArgumentNullException))]
	public void Constructor_ShouldThrowArgumentNullException_WhenDriverSearchServiceIsNull()
	{
		// Act & Assert
		new NvidiaDriverManager(_mockDeviceDetection.Object, null!, _mockDownloadService.Object, _mockInstallationService.Object);
	}

	[TestMethod]
	public async Task DiscoverLatestDriversAsync_ShouldReturnEmptyDictionary_WhenNoDevicesFound()
	{
		// Arrange
		_mockDeviceDetection.Setup(x => x.DetectDevicesAsync(It.IsAny<CancellationToken>()))
			.ReturnsAsync(new List<GpuDevice>().AsReadOnly());

		// Act
		var result = await _manager.DiscoverLatestDriversAsync();

		// Assert
		Assert.IsNotNull(result);
		Assert.AreEqual(0, result.Count);
	}

	[TestMethod]
	public async Task DiscoverLatestDriversAsync_ShouldReturnDriverMappings_WhenDevicesFound()
	{
		// Arrange
		var testDevice = CreateTestGpuDevice();
		var testDriver = CreateTestDriverInfo();

		_mockDeviceDetection.Setup(x => x.DetectDevicesAsync(It.IsAny<CancellationToken>()))
			.ReturnsAsync(new List<GpuDevice> { testDevice }.AsReadOnly());

		_mockDriverSearch.Setup(x => x.FindLatestDriverAsync(testDevice, It.IsAny<CancellationToken>()))
			.ReturnsAsync(testDriver);

		// Act
		var result = await _manager.DiscoverLatestDriversAsync();

		// Assert
		Assert.IsNotNull(result);
		Assert.AreEqual(1, result.Count);
		Assert.IsTrue(result.ContainsKey(testDevice));
		Assert.AreEqual(testDriver, result[testDevice]);
	}

	[TestMethod]
	public async Task DiscoverLatestDriversAsync_ShouldHandleDriverSearchFailure()
	{
		// Arrange
		var testDevice = CreateTestGpuDevice();

		_mockDeviceDetection.Setup(x => x.DetectDevicesAsync(It.IsAny<CancellationToken>()))
			.ReturnsAsync(new List<GpuDevice> { testDevice }.AsReadOnly());

		_mockDriverSearch.Setup(x => x.FindLatestDriverAsync(testDevice, It.IsAny<CancellationToken>()))
			.ThrowsAsync(new Exception("Driver search failed"));

		// Act
		var result = await _manager.DiscoverLatestDriversAsync();

		// Assert
		Assert.IsNotNull(result);
		Assert.AreEqual(1, result.Count);
		Assert.IsTrue(result.ContainsKey(testDevice));
		Assert.IsNull(result[testDevice]);
	}

	[TestMethod]
	public async Task UpdateDriverAsync_ShouldReturnFailure_WhenNotElevated()
	{
		// Arrange
		var testDevice = CreateTestGpuDevice();
		var testDriver = CreateTestDriverInfo();

		_mockInstallationService.Setup(x => x.IsElevated())
			.Returns(false);

		// Act
		var result = await _manager.UpdateDriverAsync(testDevice, testDriver);

		// Assert
		Assert.IsNotNull(result);
		Assert.IsFalse(result.IsSuccess);
		Assert.AreEqual(5, result.ExitCode);
		Assert.IsTrue(result.ErrorMessage!.Contains("Administrator privileges"));
	}

	[TestMethod]
	public async Task UpdateDriverAsync_ShouldReturnFailure_WhenDownloadVerificationFails()
	{
		// Arrange
		var testDevice = CreateTestGpuDevice();
		var testDriver = CreateTestDriverInfo();

		_mockInstallationService.Setup(x => x.IsElevated())
			.Returns(true);

		_mockDownloadService.Setup(x => x.DownloadDriverAsync(
				testDriver,
				It.IsAny<string>(),
				It.IsAny<IProgress<DownloadProgress>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync("fake-path.exe");

		_mockDownloadService.Setup(x => x.VerifyDownloadAsync("fake-path.exe", It.IsAny<CancellationToken>()))
			.ReturnsAsync(false);

		// Act
		var result = await _manager.UpdateDriverAsync(testDevice, testDriver);

		// Assert
		Assert.IsNotNull(result);
		Assert.IsFalse(result.IsSuccess);
		Assert.IsTrue(result.ErrorMessage!.Contains("verification"));
	}

	[TestMethod]
	public async Task UpdateDriverAsync_ShouldReturnSuccess_WhenAllStepsSucceed()
	{
		// Arrange
		var testDevice = CreateTestGpuDevice();
		var testDriver = CreateTestDriverInfo();
		var installationResult = new InstallationResult
		{
			IsSuccess = true,
			ExitCode = 0,
			RequiresRestart = true,
			InstalledVersion = testDriver.Version,
			InstallationDuration = TimeSpan.FromMinutes(5)
		};

		_mockInstallationService.Setup(x => x.IsElevated())
			.Returns(true);

		_mockDownloadService.Setup(x => x.DownloadDriverAsync(
				testDriver,
				It.IsAny<string>(),
				It.IsAny<IProgress<DownloadProgress>>(),
				It.IsAny<CancellationToken>()))
			.ReturnsAsync("fake-path.exe");

		_mockDownloadService.Setup(x => x.VerifyDownloadAsync("fake-path.exe", It.IsAny<CancellationToken>()))
			.ReturnsAsync(true);

		_mockInstallationService.Setup(x => x.InstallDriverAsync(
				"fake-path.exe",
				true,
				It.IsAny<CancellationToken>()))
			.ReturnsAsync(installationResult);

		// Act
		var result = await _manager.UpdateDriverAsync(testDevice, testDriver);

		// Assert
		Assert.IsNotNull(result);
		Assert.IsTrue(result.IsSuccess);
		Assert.AreEqual(0, result.ExitCode);
		Assert.IsTrue(result.RequiresRestart);
		Assert.AreEqual(testDriver.Version, result.InstalledVersion);
	}

	private static GpuDevice CreateTestGpuDevice()
	{
		return new GpuDevice
		{
			DeviceName = "NVIDIA GeForce RTX 4080",
			DeviceId = "VEN_10DE&DEV_2704",
			DeviceType = DeviceType.GeForce,
			FormFactor = FormFactor.Desktop,
			CurrentDriverVersion = "536.23",
			IsSupported = true
		};
	}

	private static DriverInfo CreateTestDriverInfo()
	{
		return new DriverInfo
		{
			Version = "537.13",
			ReleaseDate = DateTime.Now,
			DownloadUrl = "https://example.com/driver.exe",
			FileName = "test-driver.exe",
			FileSizeBytes = 1024 * 1024 * 500, // 500MB
			IsWhqlCertified = true,
			SupportedDeviceTypes = [DeviceType.GeForce]
		};
	}
}
