using System;
using System.Threading;
using System.Threading.Tasks;
using TestShared;
using weather_backend.Services;
using Xunit;

namespace weather_test.Services
{
    public sealed class CronJobServiceTest
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

        /// <summary>
        /// Runs on the minute, so it never actually fires during a test - what is under test here is the
        /// scheduling and shutdown path, which used to throw and used to leave a timer running.
        /// </summary>
        private sealed class TestCronJob : CronJobService
        {
            public TestCronJob(string cronExpression, RecordingLogger<TestCronJob> logger)
                : base(cronExpression, TimeZoneInfo.Utc, logger)
            {
            }

            public int WorkCount { get; private set; }

            protected override Task DoWork(CancellationToken cancellationToken)
            {
                WorkCount++;
                return Task.CompletedTask;
            }
        }

        [Fact]
        public async Task StartAsync_WhenCalled_ShouldScheduleWithoutThrowing()
        {
            var job = new TestCronJob("* * * * *", new RecordingLogger<TestCronJob>());

            // Scheduling used to fall through its own guard into a timer with a non-positive interval.
            var exception = await Record.ExceptionAsync(() => job.StartAsync(CancellationToken.None));

            Assert.Null(exception);
            Assert.NotNull(job.ExecuteTask);
            Assert.False(job.ExecuteTask.IsCompleted);
            await job.StopAsync(CancellationToken.None);
        }

        [Fact]
        public async Task StartAsync_WhenCalled_ShouldNotBlockTheHost()
        {
            var job = new TestCronJob("0 22 * * *", new RecordingLogger<TestCronJob>());

            var start = job.StartAsync(CancellationToken.None);

            Assert.Same(start, await Task.WhenAny(start, Task.Delay(Timeout)));
            await job.StopAsync(CancellationToken.None);
        }

        [Fact]
        public async Task StopAsync_WhenCalled_ShouldStopTheJobPromptly()
        {
            var job = new TestCronJob("0 22 * * *", new RecordingLogger<TestCronJob>());
            await job.StartAsync(CancellationToken.None);

            var stop = job.StopAsync(CancellationToken.None);

            // The Scheduler subclass used to override StopAsync and discard the base implementation, so
            // the job stayed scheduled after the host had shut down.
            Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(Timeout)));
            Assert.Equal(0, job.WorkCount);
        }

        [Fact]
        public async Task ExecuteTask_WhenTheJobIsStopped_ShouldComplete()
        {
            var job = new TestCronJob("0 22 * * *", new RecordingLogger<TestCronJob>());
            await job.StartAsync(CancellationToken.None);

            await job.StopAsync(CancellationToken.None);

            Assert.NotNull(job.ExecuteTask);
            Assert.True(job.ExecuteTask!.IsCompleted);
        }
    }
}
