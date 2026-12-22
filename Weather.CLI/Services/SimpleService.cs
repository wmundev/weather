using Microsoft.Extensions.Logging;

namespace Weather.CLI.Services
{
    public sealed class SimpleService(ILogger<SimpleService> logger, TimeProvider timeProvider)
    {
        private readonly ILogger<SimpleService> _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        // Delays go through the TimeProvider so tests can advance a fake clock instead of waiting; the CLI
        // passes TimeProvider.System, which waits in real time as before.
        private readonly TimeProvider _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));

        public async Task<int> DoThings()
        {
            Func<Task<int>> func = async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(3), _timeProvider);
                await Task.CompletedTask;
                return 1;
            };

            Func<Task<char>> func2 = async () =>
            {
                await Task.Delay(TimeSpan.FromSeconds(2), _timeProvider);
                await Task.CompletedTask;
                return 'c';
            };

            var result1 = await SafeExecutor(func);
            var result2 = await SafeExecutor(func2);

            return result1 + (int)result2;
        }


        public async Task<T> SafeExecutor<T>(Func<Task<T>> func)
        {
            try
            {
                // Awaited, not just returned: returning the task unawaited puts the delegate's failure
                // outside the try block, so the catch below could never observe it.
                return await func();
            }
            catch (Exception e) when (LogFailure(e))
            {
                // Never entered: LogFailure returns false, so the original exception carries on to the caller.
                throw;
            }
        }

        private bool LogFailure(Exception exception)
        {
            _logger.LogError(exception, "An error occurred while executing the function.");
            return false;
        }
    }
}
