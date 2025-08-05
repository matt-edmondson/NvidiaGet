namespace NvidiaGet.Console.Interfaces;

using NvidiaGet.Console.Commands;

using System.CommandLine;

/// <summary>
/// Factory for creating command instances with global options properly configured
/// </summary>
public interface ICommandFactory
{
	TCommand CreateCommand<TCommand>(Option<bool> verboseOption, Option<bool> silentOption) where TCommand : CommandBase;
}
