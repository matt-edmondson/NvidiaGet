namespace NvidiaGet.Console.Services;
using Microsoft.Extensions.DependencyInjection;

using NvidiaGet.Console.Commands;
using NvidiaGet.Console.Interfaces;

using System.CommandLine;

/// <summary>
/// Factory for creating command instances with global options properly configured
/// </summary>
public class CommandFactory : ICommandFactory
{
	private readonly IServiceProvider _serviceProvider;

	public CommandFactory(IServiceProvider serviceProvider)
	{
		_serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
	}

	public TCommand CreateCommand<TCommand>(Option<bool> verboseOption, Option<bool> silentOption) where TCommand : CommandBase
	{
		var command = _serviceProvider.GetRequiredService<TCommand>();

		command.Add(verboseOption);
		command.Add(silentOption);
		command.SetAction(async (ParseResult parseResult, CancellationToken cancellationToken) =>
		{
			command.Verbose = parseResult.GetValue(verboseOption);
			command.Silent = parseResult.GetValue(silentOption);
			return await command.ExecuteAsync(parseResult, cancellationToken);
		});

		return command;
	}
}
