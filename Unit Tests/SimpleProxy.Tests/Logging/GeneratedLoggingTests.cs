#nullable enable

namespace SimpleProxy.Tests.Logging
{
    using Diagnostics;
    using Extensions;
    using SimpleProxy.Logging;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;
    using NUnit.Framework;
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Verifies structured operation events and isolated per-call diagnostics
    /// </summary>
    public sealed class GeneratedLoggingTests
    {
        /// <summary>
        /// Verifies logging records structured operation names without including caller arguments
        /// </summary>
        [Test]
        public void Given_EnabledLogging_When_CallSucceeds_Should_RecordBoundariesWithoutArgumentContents()
        {
            using (var fixture = new Fixture(true))
            {
                const string privateText = "caller-private-text";
                Assert.That(fixture.Proxy.Text(privateText), Is.EqualTo(privateText));
                var events = fixture.Provider.Events.ToArray();
                Assert.That(events.Length, Is.EqualTo(3));
                Assert.That(events.All(entry => !entry.Message.Contains(privateText, StringComparison.Ordinal)), Is.True);
                Assert.That(events.All(entry => (string)entry.Properties["Method"]! == nameof(ILoggingContract.Text)), Is.True);
                var timing = events.Single(entry => entry.Category == typeof(DiagnosticsInterceptor).FullName);
                Assert.That(timing.Properties["Failed"], Is.EqualTo(false));
                Assert.That((double)timing.Properties["Milliseconds"]!, Is.GreaterThanOrEqualTo(0));
            }
        }

        /// <summary>
        /// Verifies failure logging preserves the original exception and diagnostics report failure
        /// </summary>
        [Test]
        public void Given_TargetFailure_When_Logged_Should_KeepOriginalExceptionAndRecordFailureTiming()
        {
            using (var fixture = new Fixture(true))
            {
                // NUnit executes this delegate before the enclosing resource scope ends
                // ReSharper disable once AccessToDisposedClosure
                var failure = Assert.Throws<InvalidOperationException>(() => fixture.Proxy.Fail());
                var events = fixture.Provider.Events.ToArray();
                Assert.That(events.Single(entry => entry.Level == LogLevel.Error).Exception, Is.SameAs(failure));
                Assert.That(events.Single(entry => entry.Category == typeof(DiagnosticsInterceptor).FullName).Properties["Failed"], Is.EqualTo(true));
                Assert.That(events.Count(entry => entry.Id == 2), Is.Zero);
            }
        }

        /// <summary>
        /// Verifies every concurrent suspended call receives exactly one completion timing
        /// </summary>
        /// <returns>Completion after releasing all target operations</returns>
        [Test]
        public async Task Given_ConcurrentSuspendedCalls_When_Completed_Should_RecordOneTimingPerInvocation()
        {
            using (var fixture = new Fixture(true))
            {
                var gates = Enumerable.Range(0, 32).Select(_ => new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously)).ToArray();
                var pending = gates.Select(gate => fixture.Proxy.AwaitAsync(gate.Task)).ToArray();
                Assert.That(fixture.Provider.Events.Count(entry => entry.Category == typeof(DiagnosticsInterceptor).FullName), Is.Zero);
                for (var index = gates.Length - 1; index >= 0; index--)
                {
                    gates[index].SetResult(index);
                }

                Assert.That(await Task.WhenAll(pending), Is.EqualTo(Enumerable.Range(0, 32)));
                var timings = fixture.Provider.Events.Where(entry => entry.Category == typeof(DiagnosticsInterceptor).FullName).ToArray();
                Assert.That(timings.Length, Is.EqualTo(32));
                Assert.That(timings.All(entry => (double)entry.Properties["Milliseconds"]! >= 0), Is.True);
            }
        }

        /// <summary>
        /// Verifies expected cancellation is logged as detail rather than an operational error
        /// </summary>
        /// <returns>Completion after cancellation logging assertions</returns>
        [Test]
        public async Task Given_Cancellation_When_Logged_Should_AvoidErrorLevelEvent()
        {
            using (var fixture = new Fixture(true))
            {
                using (var cancellation = new CancellationTokenSource())
                {
                    // Cancellation must run inline before the test observes the pending operation
                    // ReSharper disable once MethodHasAsyncOverload
                    cancellation.Cancel();
                    try
                    {
                        await fixture.Proxy.CancelAsync(cancellation.Token);
                        Assert.Fail("Canceled target returned success");
                    }
                    catch (OperationCanceledException)
                    {
                    }

                    Assert.That(fixture.Provider.Events.Count(entry => entry.Level == LogLevel.Error), Is.Zero);
                    Assert.That(fixture.Provider.Events.Count(entry => entry.Id == 4), Is.EqualTo(1));
                }
            }
        }

        /// <summary>
        /// Verifies disabled logging and timing hooks allocate no warmed per-call managed storage
        /// </summary>
        [Test]
        public void Given_DisabledLogging_When_Warmed_Should_AvoidTimingStateAndLogAllocations()
        {
            using (var fixture = new Fixture(false))
            {
                for (var index = 0; index < 5000; index++)
                {
                    fixture.Proxy.Echo(7);
                }

                var before = GC.GetAllocatedBytesForCurrentThread();
                var sum = 0;
                for (var index = 0; index < 10000; index++)
                {
                    sum += fixture.Proxy.Echo(7);
                }

                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.That(sum, Is.EqualTo(70000));
                Assert.That(allocated, Is.Zero);
                Assert.That(fixture.Provider.Events, Is.Empty);
            }
        }

        /// <summary>
        /// Owns one generated service and structured log capture provider
        /// </summary>
        private sealed class Fixture : IDisposable
        {
            private readonly ServiceProvider Services;

            /// <summary>
            /// Initializes enabled or disabled structured logging
            /// </summary>
            /// <param name="enabled">Whether the capture logger accepts events</param>
            public Fixture(bool enabled)
            {
                this.Provider = new CaptureProvider(enabled);
                var services = new ServiceCollection();
                services.AddLogging(builder => builder.SetMinimumLevel(LogLevel.Trace).AddProvider(this.Provider));
                services.EnableSimpleProxy(configuration => configuration.AddInterceptor<LogAttribute, LogInterceptor>().AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>());
                services.AddTransientWithProxy<ILoggingContract, LoggingTarget>();
                this.Services = services.BuildServiceProvider();
                this.Proxy = this.Services.GetRequiredService<ILoggingContract>();
            }

            /// <summary>
            /// Gets the generated operation service
            /// </summary>
            public ILoggingContract Proxy { get; }

            /// <summary>
            /// Gets captured structured events
            /// </summary>
            public CaptureProvider Provider { get; }

            /// <inheritdoc/>
            public void Dispose()
            {
                this.Services.Dispose();
                this.Provider.Dispose();
            }
        }

        /// <summary>
        /// Captures structured events safely from concurrent completion hooks
        /// </summary>
        private sealed class CaptureProvider : ILoggerProvider
        {
            private readonly bool Enabled;
            public readonly ConcurrentQueue<CapturedEvent> Events = new ConcurrentQueue<CapturedEvent>();

            /// <summary>
            /// Initializes capture filtering
            /// </summary>
            /// <param name="enabled">Whether events are accepted</param>
            public CaptureProvider(bool enabled)
            {
                this.Enabled = enabled;
            }

            /// <inheritdoc/>
            public ILogger CreateLogger(string categoryName) => new CaptureLogger(this, categoryName, this.Enabled);

            /// <inheritdoc/>
            public void Dispose()
            {
            }
        }

        /// <summary>
        /// Records generated LoggerMessage state without relying on formatted text alone
        /// </summary>
        private sealed class CaptureLogger : ILogger
        {
            private readonly CaptureProvider Provider;
            private readonly string Category;
            private readonly bool Enabled;

            /// <summary>
            /// Initializes category-specific capture
            /// </summary>
            /// <param name="provider">Thread-safe capture queue</param>
            /// <param name="category">Logger category</param>
            /// <param name="enabled">Whether events are accepted</param>
            public CaptureLogger(CaptureProvider provider, string category, bool enabled)
            {
                this.Provider = provider;
                this.Category = category;
                this.Enabled = enabled;
            }

            /// <inheritdoc/>
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            /// <inheritdoc/>
            public bool IsEnabled(LogLevel logLevel) => this.Enabled;

            /// <inheritdoc/>
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                var properties = ((IEnumerable<KeyValuePair<string, object?>>)state!).ToDictionary(pair => pair.Key, pair => pair.Value);
                this.Provider.Events.Enqueue(new CapturedEvent(this.Category, logLevel, eventId.Id, exception, formatter(state, exception), properties));
            }
        }

        /// <summary>
        /// Holds one immutable observation of a structured log event
        /// </summary>
        private sealed class CapturedEvent
        {
            public readonly string Category;
            public readonly LogLevel Level;
            public readonly int Id;
            public readonly Exception? Exception;
            public readonly string Message;
            public readonly IReadOnlyDictionary<string, object?> Properties;

            /// <summary>
            /// Initializes a captured operation event
            /// </summary>
            /// <param name="category">Logger category</param>
            /// <param name="level">Event level</param>
            /// <param name="id">Stable event identifier</param>
            /// <param name="exception">Original exception when present</param>
            /// <param name="message">Rendered event text</param>
            /// <param name="properties">Structured event values</param>
            public CapturedEvent(
                string category,
                LogLevel level,
                int id,
                Exception? exception,
                string message,
                IReadOnlyDictionary<string, object?> properties)
            {
                this.Category = category;
                this.Level = level;
                this.Id = id;
                this.Exception = exception;
                this.Message = message;
                this.Properties = properties;
            }
        }

        /// <summary>
        /// Supplies controlled target outcomes for structured logging checks
        /// </summary>
        private sealed class LoggingTarget : ILoggingContract
        {
            /// <inheritdoc/>
            public int Echo(int value) => value;

            /// <inheritdoc/>
            public int Fail() => throw new InvalidOperationException("Logged target failure");

            /// <inheritdoc/>
            public Task<int> AwaitAsync(Task<int> pending) => pending;

            /// <inheritdoc/>
            public Task<int> CancelAsync(CancellationToken cancellationToken) => Task.FromCanceled<int>(cancellationToken);

            /// <inheritdoc/>
            public string Text(string text) => text;
        }
    }
}
