namespace NvidiaGet.Console.Commands;
using NvidiaGet.Console.Interfaces;

using System.CommandLine;
using System.Threading;
using System.Threading.Tasks;

public abstract class CommandBase : Command, ICommand
{
	protected CommandBase(string name, string? description = null) : base(name, description) { }

	public bool Verbose { get; set; }
	public bool Silent { get; set; }

	public abstract Task<int> ExecuteAsync(ParseResult parseResult, CancellationToken cancellationToken = default);
}
