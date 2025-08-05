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
		services.AddTransient<DetectCommand>();
		services.AddTransient<UpdateCommand>();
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

			var detectCommand = commandFactory.CreateCommand<DetectCommand>(verboseOption, silentOption);
			var updateCommand = commandFactory.CreateCommand<UpdateCommand>(verboseOption, silentOption);
			var rootCommand = new RootCommand("NVIDIA Driver Manager")
			{
				verboseOption,
				silentOption,
				detectCommand,
				updateCommand,
			};

			return rootCommand;
		});

		return services;
	}
}
