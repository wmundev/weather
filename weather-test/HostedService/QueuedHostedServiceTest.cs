using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using TestShared;
using weather_backend.HostedService;
using Xunit;

namespace weather_test.HostedService
{
    public sealed class QueuedHostedServiceTest
    {
        [Fact]
        public async Task StopAsync_WhenItemsAreQueued_ShouldRunThemAndStopWithoutLoggingAnError()
        {
            var queue = new DefaultBackgroundTaskQueue(10);
            var logger = new RecordingLogger<QueuedHostedService>();
            var sut = new QueuedHostedService(queue, logger);
            var completed = 0;

            await sut.StartAsync(CancellationToken.None);
            for (var i = 0; i < 3; i++)
            {
                await queue.QueueBackgroundWorkItemAsync(_ =>
                {
                    Interlocked.Increment(ref completed);
                    return ValueTask.CompletedTask;
                });
            }

            await sut.StopAsync(CancellationToken.None);

            Assert.Equal(3, completed);
            // Draining the queue closes the channel; reading a closed channel used to be logged as a failed
            // work item, over and over, until the host cancelled the loop.
            Assert.DoesNotContain(logger.Messages, message => message.Contains("Error occurred", StringComparison.Ordinal));
        }

        [Fact]
        public async Task StopAsync_WhenAnItemIsRunning_ShouldLetItFinish()
        {
            var queue = new DefaultBackgroundTaskQueue(10);
            var sut = new QueuedHostedService(queue, new RecordingLogger<QueuedHostedService>());
            var started = new TaskCompletionSource();
            var release = new TaskCompletionSource();
            var finished = false;

            await sut.StartAsync(CancellationToken.None);
            await queue.QueueBackgroundWorkItemAsync(async token =>
            {
                started.SetResult();
                await release.Task.WaitAsync(token);
                finished = true;
            });
            await started.Task;

            var stopping = sut.StopAsync(CancellationToken.None);
            // Long enough for a premature cancellation to reach the item before it is released.
            await Task.Delay(100);
            release.SetResult();
            await stopping;

            Assert.True(finished);
        }

        [Fact]
        public async Task StopAsync_WhenTheShutdownTimeoutPasses_ShouldCancelTheRunningItemAndReturn()
        {
            var queue = new DefaultBackgroundTaskQueue(10);
            var logger = new RecordingLogger<QueuedHostedService>();
            var sut = new QueuedHostedService(queue, logger);
            var started = new TaskCompletionSource();
            var cancelled = new TaskCompletionSource();

            await sut.StartAsync(CancellationToken.None);
            await queue.QueueBackgroundWorkItemAsync(async token =>
            {
                token.Register(cancelled.SetResult);
                started.SetResult();
                await Task.Delay(Timeout.Infinite, token);
            });
            await queue.QueueBackgroundWorkItemAsync(_ => ValueTask.CompletedTask);
            await started.Task;

            using var shutdownTimeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));
            await sut.StopAsync(shutdownTimeout.Token).WaitAsync(TimeSpan.FromSeconds(10));

            await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
            Assert.Contains(logger.Messages, message => message.Contains("Shutdown timed out", StringComparison.Ordinal));
            Assert.DoesNotContain(logger.Messages, message => message.Contains("flushed", StringComparison.Ordinal));
        }

        [Fact]
        public async Task StopAsync_WhenCalledTwice_ShouldNotThrow()
        {
            var sut = new QueuedHostedService(new DefaultBackgroundTaskQueue(10), new RecordingLogger<QueuedHostedService>());
            await sut.StartAsync(CancellationToken.None);

            await sut.StopAsync(CancellationToken.None);
            var exception = await Record.ExceptionAsync(() => sut.StopAsync(CancellationToken.None));

            Assert.Null(exception);
        }

        [Fact]
        public async Task QueueBackgroundWorkItemAsync_WhenManyThreadsWrite_ShouldDeliverEveryItem()
        {
            var queue = new DefaultBackgroundTaskQueue(1000);
            var delivered = new HashSet<int>();

            await Task.WhenAll(Repeat(200, i => Task.Run(async () =>
                await queue.QueueBackgroundWorkItemAsync(_ =>
                {
                    delivered.Add(i);
                    return ValueTask.CompletedTask;
                }))));

            for (var i = 0; i < 200; i++)
            {
                var workItem = await queue.DequeueAsync(CancellationToken.None);
                await workItem(CancellationToken.None);
            }

            // Distinct items, so one delivered twice in place of another that was lost is caught too.
            Assert.Equal(200, delivered.Count);
        }

        private static Task[] Repeat(int count, Func<int, Task> factory)
        {
            var tasks = new Task[count];
            for (var i = 0; i < count; i++)
            {
                tasks[i] = factory(i);
            }

            return tasks;
        }
    }
}
