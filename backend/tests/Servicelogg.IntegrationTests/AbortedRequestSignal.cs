using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Servicelogg.IntegrationTests;

// Tells a test when the server has finished a request that its client stopped waiting for. The client's call ends as
// soon as it is cancelled, but the server goes on, and the test must wait for it before it looks in the database.
public sealed class AbortedRequestSignal : IStartupFilter
{
    private readonly TaskCompletionSource finished = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Finished => finished.Task;

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(async (context, nextMiddleware) =>
        {
            try
            {
                await nextMiddleware(context);
            }
            finally
            {
                if (context.RequestAborted.IsCancellationRequested)
                {
                    finished.TrySetResult();
                }
            }
        });
        next(app);
    };
}
