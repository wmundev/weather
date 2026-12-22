using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace weather_backend.HostedService
{
    public sealed class QueuedHostedService : BackgroundService
    {
        private readonly ILogger<QueuedHostedService> _logger;
        private readonly IBackgroundTaskQueue _taskQueue;
        private int count;

        public QueuedHostedService(
            IBackgroundTaskQueue taskQueue,
            ILogger<QueuedHostedService> logger)
        {
            (_taskQueue, _logger) = (taskQueue, logger);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            // The service name is a parameter rather than part of the template: an interpolated string
            // arrives at the provider already flattened, leaving nothing structured to filter on.
            _logger.LogInformation("{ServiceName} is running", nameof(QueuedHostedService));

            return ProcessTaskQueueAsync(stoppingToken);
        }

        private async Task ProcessTaskQueueAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
                try
                {
                    var workItem =
                        await _taskQueue.DequeueAsync(stoppingToken);

                    _logger.LogDebug("Dequeued a background work item");
                    await workItem(stoppingToken);
                    count += 1;
                    _logger.LogDebug("Completed background work item {CompletedCount}", count);
                }
                catch (OperationCanceledException ex) when (stoppingToken.IsCancellationRequested)
                {
                    _logger.LogInformation(ex, "Background queue processing cancelled during shutdown");
                }
                catch (ChannelClosedException)
                {
                    // StopAsync completed the queue and every item has been drained. Without this the loop
                    // would catch the closed-channel error below and spin, logging it, until cancellation.
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing task work item.");
                }
        }

        public override async Task StopAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("{ServiceName} is stopping", nameof(QueuedHostedService));

            _taskQueue.Complete();

            // Wait for the loop itself, not for the queue to be empty: an empty queue only means the last item
            // was handed out, not that it finished. stoppingToken is the host's shutdown timeout, after which
            // base.StopAsync cancels whatever is still running.
            if (ExecuteTask is { } processing)
            {
                await processing.WaitAsync(stoppingToken).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

                if (processing.IsCompleted)
                {
                    _logger.LogInformation("All queued work items flushed after {CompletedCount} completed", count);
                }
                else
                {
                    _logger.LogWarning("Shutdown timed out after {CompletedCount} work items completed; cancelling the rest", count);
                }
            }

            await base.StopAsync(stoppingToken);
        }
    }
}
