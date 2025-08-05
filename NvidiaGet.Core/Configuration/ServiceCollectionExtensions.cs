namespace NvidiaGet.Core.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Interfaces;
using NvidiaGet.Core.Services;

/// <summary>
/// Extension methods for configuring dependency injection services
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Adds all NVIDIA driver management services to the dependency injection container
	/// </summary>
	/// <param name="services">The service collection</param>
	/// <returns>The service collection for method chaining</returns>
	public static IServiceCollection AddNvidiaDriverServices(this IServiceCollection services)
	{
		// Register core services
		services.AddTransient<IDeviceDetectionService, DeviceDetectionService>();
		services.AddTransient<IDriverSearchService, NvidiaDriverSearchService>();
		services.AddTransient<IDriverDownloadService, DriverDownloadService>();
		services.AddTransient<IDriverInstallationService, DriverInstallationService>();

		// Register the main orchestrator
		services.AddTransient<INvidiaDriverManager, NvidiaDriverManager>();

		// Configure HTTP client for driver searches and downloads
		services.AddHttpClient<IDriverSearchService, NvidiaDriverSearchService>(client =>
		{
			client.DefaultRequestHeaders.UserAgent.ParseAdd(
				"Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/119.0.0.0 Safari/537.36");
			client.Timeout = TimeSpan.FromMinutes(5);
		});

		services.AddHttpClient<IDriverDownloadService, DriverDownloadService>(client =>
		{
			client.Timeout = TimeSpan.FromMinutes(30);
		});

		return services;
	}

	/// <summary>
	/// Adds logging services configured for console output
	/// </summary>
	/// <param name="services">The service collection</param>
	/// <param name="logLevel">The minimum log level</param>
	/// <returns>The service collection for method chaining</returns>
	public static IServiceCollection AddConsoleLogging(this IServiceCollection services, LogLevel logLevel = LogLevel.Information)
	{
		services.AddLogging(builder =>
		{
			builder.AddConsole();
			builder.SetMinimumLevel(logLevel);
		});

		return services;
	}
}
