using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Servicelogg.IntegrationTests;

// A hook after each SQL command that EF Core has run, which gets the command's text. A test can hold a call there,
// between two of its commands, and decide what other calls meet in the database.
public sealed class PausingCommandInterceptor(Func<string, Task> afterCommand) : DbCommandInterceptor
{
    public override async ValueTask<DbDataReader> ReaderExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        DbDataReader result,
        CancellationToken cancellationToken = default)
    {
        await afterCommand(command.CommandText);
        return result;
    }

    public override async ValueTask<int> NonQueryExecutedAsync(
        DbCommand command,
        CommandExecutedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await afterCommand(command.CommandText);
        return result;
    }
}
