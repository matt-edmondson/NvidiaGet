namespace NvidiaGet.Console.Interfaces;
using System.CommandLine;

public interface ICommand
{
	public bool Verbose { get; set; }
	public bool Silent { get; set; }

	public Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default);
}
