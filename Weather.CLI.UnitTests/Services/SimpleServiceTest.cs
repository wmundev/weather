using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using TestShared;
using Weather.CLI.Services;

namespace Weather.CLI.UnitTests.Services
{
    public class SimpleServiceTest
    {
        [Fact]
        public async Task DoThings_WhenCalled_ShouldReturn100()
        {
            // Arrange
            var logger = Substitute.For<ILogger<SimpleService>>();
            var timeProvider = new FakeTimeProvider();
            var simpleService = new SimpleService(logger, timeProvider);

            // Act
            var result = await AdvanceUntilCompleted(timeProvider, simpleService.DoThings());

            // Assert

            Assert.Equal(100, result);
        }

        [Fact]
        public async Task DoThings_WhenLessThanTheCombinedDelayHasPassed_ShouldNotComplete()
        {
            var logger = Substitute.For<ILogger<SimpleService>>();
            var timeProvider = new FakeTimeProvider();
            var simpleService = new SimpleService(logger, timeProvider);

            var task = simpleService.DoThings();
            // The two delays run one after the other: 3 s, then 2 s.
            timeProvider.Advance(TimeSpan.FromSeconds(3));
            timeProvider.Advance(TimeSpan.FromSeconds(1.9));

            Assert.False(task.IsCompleted);
            Assert.Equal(100, await AdvanceUntilCompleted(timeProvider, task));
        }

        [Fact]
        public async Task SafeExecutor_WhenCalledWithFuncThatThrowsException_ShouldThrowException()
        {
            // Arrange
            var logger = Substitute.For<ILogger<SimpleService>>();
            var simpleService = new SimpleService(logger, TimeProvider.System);

            // Act
            Func<Task<int>> func = async () =>
            {
                // Yields rather than waiting 3 s: all that matters is that the failure arrives asynchronously.
                await Task.Yield();
                throw new Exception();
            };

            // Assert
            await Assert.ThrowsAsync<Exception>(() => simpleService.SafeExecutor<int>(func));
        }

        [Fact]
        public async Task SafeExecutor_WhenTheDelegateFails_ShouldLogTheFailure()
        {
            // Arrange
            var logger = new RecordingLogger<SimpleService>();
            var simpleService = new SimpleService(logger, TimeProvider.System);

            Func<Task<int>> func = async () =>
            {
                await Task.Yield();
                throw new InvalidOperationException("boom");
            };

            // Act
            await Assert.ThrowsAsync<InvalidOperationException>(() => simpleService.SafeExecutor(func));

            // Assert: returning the task without awaiting it put the failure outside the try block, so
            // the catch - and this log call - could never run.
            Assert.Contains(logger.Messages, message => message.Contains("An error occurred", StringComparison.Ordinal));
        }

        /// <summary>
        /// Moves the fake clock forward a second at a time until the task finishes, so a delay registered after
        /// the previous one completes still sees time pass. Bounded so a regression fails instead of hanging.
        /// </summary>
        private static async Task<T> AdvanceUntilCompleted<T>(FakeTimeProvider timeProvider, Task<T> task)
        {
            var stopwatch = Stopwatch.StartNew();
            while (!task.IsCompleted && stopwatch.Elapsed < TimeSpan.FromSeconds(10))
            {
                timeProvider.Advance(TimeSpan.FromSeconds(1));
                // A brief real wait: the code after each delay is posted to the test's synchronization context
                // rather than run inline, so give it a moment to resume and start the next delay.
                await Task.WhenAny(task, Task.Delay(TimeSpan.FromMilliseconds(10)));
            }

            Assert.True(task.IsCompleted, "The task did not complete as the fake clock advanced.");
            return await task;
        }
    }
}
