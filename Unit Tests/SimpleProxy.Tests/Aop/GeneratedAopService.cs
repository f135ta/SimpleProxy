#nullable enable

namespace SimpleProxy.Tests.Aop
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using System.Threading.Tasks.Sources;

    /// <summary>
    /// Exposes deterministic target completion and consumption observations
    /// </summary>
    public sealed class GeneratedAopService : IGeneratedAopService
    {
        private readonly SingleUseSource Source = new SingleUseSource();

        /// <summary>
        /// Gets the target task reused by completed calls
        /// </summary>
        public Task<int> Completed { get; } = Task.FromResult(1234);

        /// <summary>
        /// Gets the gate controlling suspended target operations
        /// </summary>
        public TaskCompletionSource<int> Completion { get; } = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>
        /// Gets the original failure for identity and aggregation checks
        /// </summary>
        public Exception Failure { get; } = new InvalidOperationException("Target failure");

        /// <summary>
        /// Gets the number of target calls
        /// </summary>
        public int Calls { get; private set; }

        /// <summary>
        /// Gets the most recently received argument
        /// </summary>
        public int LastValue { get; private set; }

        /// <summary>
        /// Gets the number of source result reads
        /// </summary>
        public int SourceReads => this.Source.Reads;

        /// <inheritdoc/>
        public int Echo(int value)
        {
            this.Calls++;
            this.LastValue = value;
            return value;
        }

        /// <inheritdoc/>
        public void Execute(int value)
        {
            this.Echo(value);
        }

        /// <inheritdoc/>
        [AopOffset(3)]
        public int Annotated([AopOffset(5)] int value) => this.Echo(value);

        /// <inheritdoc/>
        public Task<int> CompletedAsync(int value)
        {
            this.Echo(value);
            return this.Completed;
        }

        /// <inheritdoc/>
        public ValueTask<int> InlineAsync(int value) => new ValueTask<int>(this.Echo(value));

        /// <inheritdoc/>
        public Task<int> PendingAsync(int value)
        {
            this.Echo(value);
            return this.Completion.Task;
        }

        /// <inheritdoc/>
        public ValueTask<int> PendingValueAsync(int value) => new ValueTask<int>(this.PendingAsync(value));

        /// <inheritdoc/>
        public Task RunAsync(int value) => this.PendingAsync(value);

        /// <inheritdoc/>
        public ValueTask RunValueAsync(int value) => new ValueTask(this.PendingAsync(value));

        /// <inheritdoc/>
        public int Fail(int value)
        {
            this.Echo(value);
            throw this.Failure;
        }

        /// <inheritdoc/>
        public Task<int> CancelAsync(CancellationToken cancellationToken) => Task.FromCanceled<int>(cancellationToken);

        /// <inheritdoc/>
        public ValueTask<int> ReadOnceAsync() => this.Source.Create();

        /// <summary>
        /// Detects accidental repeated consumption of a completed value-task source
        /// </summary>
        private sealed class SingleUseSource : IValueTaskSource<int>
        {
            /// <summary>
            /// Gets the number of result reads
            /// </summary>
            public int Reads { get; private set; }

            /// <summary>
            /// Creates the single permitted operation
            /// </summary>
            /// <returns>Source-backed value task</returns>
            public ValueTask<int> Create() => new ValueTask<int>(this, 0);

            /// <inheritdoc/>
            public int GetResult(short token)
            {
                this.Reads++;

                if (this.Reads != 1)
                {
                    throw new InvalidOperationException("Value task consumed more than once");
                }

                return 42;
            }

            /// <inheritdoc/>
            public ValueTaskSourceStatus GetStatus(short token) => ValueTaskSourceStatus.Succeeded;

            /// <inheritdoc/>
            public void OnCompleted(Action<object?> continuation, object? state, short token, ValueTaskSourceOnCompletedFlags flags)
            {
                throw new InvalidOperationException("Completed source must not register a continuation");
            }
        }
    }
}
