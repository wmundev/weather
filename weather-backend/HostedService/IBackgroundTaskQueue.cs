using System;
using System.Threading;
using System.Threading.Tasks;

namespace weather_backend.HostedService
{
    public interface IBackgroundTaskQueue
    {
        ValueTask QueueBackgroundWorkItemAsync(
            Func<CancellationToken, ValueTask> workItem);

        ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(
            CancellationToken cancellationToken);

        /// <summary>
        /// Stops the queue taking new items. Items already queued can still be dequeued; after the last one,
        /// <see cref="DequeueAsync"/> throws <see cref="System.Threading.Channels.ChannelClosedException"/>.
        /// </summary>
        void Complete();
    }
}
