namespace CvUpAPI.DbAdmin
{
    // PostgreSQL renames a database only when nothing is connected to it. While the gate is
    // closed (a few seconds) requests wait instead of failing: an error on a token refresh
    // would log the user out.
    public class DbSwapGate
    {
        private volatile TaskCompletionSource? _closed;

        public void Close() => _closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        public void Open()
        {
            var closed = _closed;
            _closed = null;
            closed?.TrySetResult();
        }

        public Task WaitAsync(CancellationToken cancel) => _closed?.Task.WaitAsync(cancel) ?? Task.CompletedTask;
    }

    public class DbSwapGateMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly DbSwapGate _gate;

        public DbSwapGateMiddleware(RequestDelegate next, DbSwapGate gate)
        {
            _next = next;
            _gate = gate;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // The page follows the import through this one, and it does not use the database
            if (!context.Request.Path.StartsWithSegments("/DbAdmin/GetImportStatus"))
            {
                await _gate.WaitAsync(context.RequestAborted);
            }

            await _next(context);
        }
    }
}
