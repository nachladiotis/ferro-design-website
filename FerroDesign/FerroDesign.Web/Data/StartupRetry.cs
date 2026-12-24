using System.Diagnostics;
using Npgsql;

namespace FerroDesign.Web.Data;

/// <summary>Waits for a database that is not reachable yet, for example because it is still starting.</summary>
public static class StartupRetry
{
    /// <summary>
    /// Repeats <paramref name="action"/> while the database is unavailable. Once <paramref name="limit"/>
    /// has passed the last error is thrown; other errors are thrown at once. A zero limit means one attempt.
    /// </summary>
    public static async Task RunAsync(Func<CancellationToken, Task> action, TimeSpan limit, TimeSpan delay, CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        while (true)
        {
            try
            {
                await action(cancellationToken);
                return;
            }
            catch (Exception error) when (IsDatabaseUnavailable(error) && Stopwatch.GetElapsedTime(started) < limit)
            {
                await Task.Delay(delay, cancellationToken);
            }
        }
    }

    /// <summary>
    /// True when the database could not be reached, or answered that it is starting or stopping. False when
    /// it refused the login, had no free connections or rejected a command: waiting would hide the real problem.
    /// Looks at inner errors too, because EF Core may wrap the original one.
    /// </summary>
    public static bool IsDatabaseUnavailable(Exception error)
    {
        var unreachable = false;
        for (var current = error; current is not null; current = current.InnerException)
        {
            // The server answered, so its own error code decides.
            if (current is PostgresException answer)
            {
                return answer.SqlState is PostgresErrorCodes.CannotConnectNow
                    or PostgresErrorCodes.AdminShutdown
                    or PostgresErrorCodes.CrashShutdown;
            }

            unreachable |= current is NpgsqlException { IsTransient: true };
        }

        return unreachable;
    }
}
