namespace NvidiaGet.Console;
using System.CommandLine;
using System.CommandLine.Parsing;
using System.Runtime.InteropServices;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NvidiaGet.Core.Configuration;
using NvidiaGet.Console.Commands;
using NvidiaGet.Console.Extensions;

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

		// Create the root command with global options
		var rootCommand = new RootCommand("NVIDIA Driver Manager - Automatically detects and updates NVIDIA drivers");

		// Global options that apply to all commands
		var verboseOption = new Option<bool>("--verbose", "-v")
		{
			Description = "Enable verbose logging"
		};

		var silentOption = new Option<bool>("--silent", "-s")
		{
			Description = "Run in silent mode (minimal output)"
		};

		rootCommand.Add(verboseOption);
		rootCommand.Add(silentOption);

		// Create command instances and set up their actions with global option access
		var detectCommand = serviceProvider.GetRequiredService<DetectCommand>();
		var updateCommand = serviceProvider.GetRequiredService<UpdateCommand>();

		// Set up DetectCommand action with global options
		detectCommand.SetAction(async (ParseResult parseResult, CancellationToken cancellationToken) =>
		{
			var verbose = parseResult.GetValue(verboseOption);
			var silent = parseResult.GetValue(silentOption);
			return await detectCommand.ExecuteAsync(verbose, silent, cancellationToken);
		});

		// Set up UpdateCommand action with global options
		updateCommand.SetAction(async (ParseResult parseResult, CancellationToken cancellationToken) =>
		{
			var verbose = parseResult.GetValue(verboseOption);
			var silent = parseResult.GetValue(silentOption);

			// Get command-specific options
			var force = parseResult.GetValue(updateCommand.ForceOption);
			var skipElevationCheck = parseResult.GetValue(updateCommand.SkipElevationCheckOption);
			var downloadOnly = parseResult.GetValue(updateCommand.DownloadOnlyOption);

			return await updateCommand.ExecuteAsync(verbose, silent, force, skipElevationCheck, downloadOnly, cancellationToken);
		});

		rootCommand.Add(detectCommand);
		rootCommand.Add(updateCommand);

		// Set default action (when no command is specified, run detect)
		rootCommand.SetAction(async (ParseResult parseResult, CancellationToken cancellationToken) =>
		{
			var verbose = parseResult.GetValue(verboseOption);
			var silent = parseResult.GetValue(silentOption);

			var defaultDetectCommand = serviceProvider.GetRequiredService<DetectCommand>();
			return await defaultDetectCommand.ExecuteAsync(verbose, silent, cancellationToken);
		});

		// Parse and invoke
		var parseResult = rootCommand.Parse(args);
		return await parseResult.InvokeAsync();
	}
}
