namespace PersonalFinance.Engine.IntegrationTests;

internal static class BoundedPolling
{
    public static async Task<T> WaitAsync<T>(Func<Task<T>> read, Func<T, bool> completed, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (true)
        {
            var value = await read();
            if (completed(value)) return value;
            if (DateTimeOffset.UtcNow >= deadline) throw new TimeoutException("The bounded asynchronous condition was not reached.");
            await Task.Delay(TimeSpan.FromMilliseconds(25), cancellationToken);
        }
    }
}
