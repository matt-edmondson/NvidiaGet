namespace NvidiaGet.Console.Extensions;
using Microsoft.Extensions.DependencyInjection;
using NvidiaGet.Console.Commands;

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

		return services;
	}
}
