namespace NvidiaGet.Console;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NvidiaGet.Console.Extensions;
using NvidiaGet.Core.Configuration;

using System.CommandLine;
using System.Runtime.InteropServices;

class Program
{
	static async Task<int> Main(string[] args)
	{
		// Check if running on Windows first
		if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			System.Console.WriteLine("NVIDIA Driver Manager");
			System.Console.WriteLine("====================");
			System.Console.WriteLine();
			System.Console.WriteLine("❌ Error: This application is only supported on Windows.");
			System.Console.WriteLine("   NVIDIA driver management requires Windows-specific APIs.");
			System.Console.WriteLine();
			System.Console.WriteLine("Supported platforms:");
			System.Console.WriteLine("  • Windows 10 (version 1903 or later)");
			System.Console.WriteLine("  • Windows 11");
			System.Console.WriteLine("  • Windows Server 2019/2022");
			System.Console.WriteLine();
			return 1;
		}

		// Set up dependency injection
		var services = new ServiceCollection();
		services.AddNvidiaDriverServices();
		services.AddConsoleCommands();
		services.AddLogging(builder => builder.AddConsole());

		using var serviceProvider = services.BuildServiceProvider();
		var rootCommand = serviceProvider.GetRequiredService<RootCommand>();
		var parseResult = rootCommand.Parse(args);

		return await parseResult.InvokeAsync();
	}
}
