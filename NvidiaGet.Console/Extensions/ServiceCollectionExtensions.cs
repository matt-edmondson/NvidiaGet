namespace NvidiaGet.Console.Extensions;
using Microsoft.Extensions.DependencyInjection;

using NvidiaGet.Console.Commands;
using NvidiaGet.Console.Services;

using System.CommandLine;

/// <summary>
/// Extension methods for configuring console application services
/// </summary>
public static class ServiceCollectionExtensions
{
	/// <summary>
	/// Adds command classes to the dependency injection container
	/// </summary>
	/// <param name="services">The service collection</param>
	/// <returns>The service collection for method chaining</returns>
	public static IServiceCollection AddConsoleCommands(this IServiceCollection services)
	{
				// Register all granular commands
		services.AddTransient<GetCurrentVersionCommand>();
		services.AddTransient<ListAvailableVersionsCommand>();
		services.AddTransient<InstallLatestCommand>();
		services.AddTransient<InstallSpecificVersionCommand>();
		services.AddTransient<UninstallCurrentCommand>();
		services.AddTransient<UninstallSpecificVersionCommand>();
		services.AddTransient<ListInstalledVersionsCommand>();
		services.AddTransient<GetNvidiaSettingsCommand>();
		services.AddTransient<SetNvidiaSettingsCommand>();
		services.AddTransient<ResetNvidiaSettingsCommand>();
		services.AddTransient<GetPowerModeCommand>();
		services.AddTransient<SetPowerModeCommand>();
		services.AddTransient<GetOpenGLGpuCommand>();
		services.AddTransient<SetOpenGLGpuCommand>();

		services.AddTransient<CommandFactory>();
		services.AddTransient(sp =>
		{
			var commandFactory = sp.GetRequiredService<CommandFactory>();

			var verboseOption = new Option<bool>("--verbose", "-v")
			{
				Description = "Enable verbose output for detailed logging"
			};

			var silentOption = new Option<bool>("--silent", "-s")
			{
				Description = "Suppress all output except errors"
			};

						// Create all granular commands
			var getCurrentVersionCommand = commandFactory.CreateCommand<GetCurrentVersionCommand>(verboseOption, silentOption);
			var listAvailableVersionsCommand = commandFactory.CreateCommand<ListAvailableVersionsCommand>(verboseOption, silentOption);
			var installLatestCommand = commandFactory.CreateCommand<InstallLatestCommand>(verboseOption, silentOption);
			var installSpecificVersionCommand = commandFactory.CreateCommand<InstallSpecificVersionCommand>(verboseOption, silentOption);
			var uninstallCurrentCommand = commandFactory.CreateCommand<UninstallCurrentCommand>(verboseOption, silentOption);
			var uninstallSpecificVersionCommand = commandFactory.CreateCommand<UninstallSpecificVersionCommand>(verboseOption, silentOption);
			var listInstalledVersionsCommand = commandFactory.CreateCommand<ListInstalledVersionsCommand>(verboseOption, silentOption);
			var getNvidiaSettingsCommand = commandFactory.CreateCommand<GetNvidiaSettingsCommand>(verboseOption, silentOption);
			var setNvidiaSettingsCommand = commandFactory.CreateCommand<SetNvidiaSettingsCommand>(verboseOption, silentOption);
			var resetNvidiaSettingsCommand = commandFactory.CreateCommand<ResetNvidiaSettingsCommand>(verboseOption, silentOption);
			var getPowerModeCommand = commandFactory.CreateCommand<GetPowerModeCommand>(verboseOption, silentOption);
			var setPowerModeCommand = commandFactory.CreateCommand<SetPowerModeCommand>(verboseOption, silentOption);
			var getOpenGLGpuCommand = commandFactory.CreateCommand<GetOpenGLGpuCommand>(verboseOption, silentOption);
			var setOpenGLGpuCommand = commandFactory.CreateCommand<SetOpenGLGpuCommand>(verboseOption, silentOption);

			var rootCommand = new RootCommand("NVIDIA Driver Manager")
			{
				verboseOption,
				silentOption,
				getCurrentVersionCommand,
				listAvailableVersionsCommand,
				installLatestCommand,
				installSpecificVersionCommand,
				uninstallCurrentCommand,
				uninstallSpecificVersionCommand,
				listInstalledVersionsCommand,
				getNvidiaSettingsCommand,
				setNvidiaSettingsCommand,
				resetNvidiaSettingsCommand,
				getPowerModeCommand,
				setPowerModeCommand,
				getOpenGLGpuCommand,
				setOpenGLGpuCommand,
			};

			return rootCommand;
		});

		return services;
	}
}
