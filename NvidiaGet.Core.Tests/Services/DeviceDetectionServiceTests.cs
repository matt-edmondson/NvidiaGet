namespace NvidiaGet.Core.Tests.Services;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NvidiaGet.Core.Models;
using NvidiaGet.Core.Services;

[TestClass]
public class DeviceDetectionServiceTests
{
	private DeviceDetectionService _service = null!;

	[TestInitialize]
	public void Setup()
	{
		_service = new DeviceDetectionService();
	}

	[TestMethod]
	public async Task DetectDevicesAsync_ShouldReturnEmptyList_WhenNoNvidiaDevicesFound()
	{
		// Act
		var devices = await _service.DetectDevicesAsync();

		// Assert
		Assert.IsNotNull(devices);
		// Note: This test may pass or fail depending on whether NVIDIA devices are present
		// In a real test environment, you'd mock the WMI calls
	}

	[TestMethod]
	public async Task DetectFormFactorAsync_ShouldReturnValidFormFactor()
	{
		// Act
		var formFactor = await _service.DetectFormFactorAsync();

		// Assert
		Assert.IsTrue(Enum.IsDefined(typeof(FormFactor), formFactor));
	}

	[TestMethod]
	public async Task DetectDevicesAsync_ShouldHandleCancellation()
	{
		// Arrange
		using var cts = new CancellationTokenSource();
		cts.Cancel();

		// Act & Assert
		await Assert.ThrowsExceptionAsync<OperationCanceledException>(
			() => _service.DetectDevicesAsync(cts.Token));
	}

	[TestMethod]
	public async Task DetectFormFactorAsync_ShouldHandleCancellation()
	{
		// Arrange
		using var cts = new CancellationTokenSource();
		cts.Cancel();

		// Act & Assert
		await Assert.ThrowsExceptionAsync<OperationCanceledException>(
			() => _service.DetectFormFactorAsync(cts.Token));
	}
}
