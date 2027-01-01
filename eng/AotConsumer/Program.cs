namespace SimpleProxy.AotConsumer
{
    using System;
    using System.Collections.Generic;
    using System.Threading;
    using System.Threading.Tasks;
    using AotContracts;
    using Configuration;
    using Caching;
    using Core.Aop;
    using Core.Contracts;
    using Core.Generation;
    using Diagnostics;
    using Extensions;
    using Logging;
    using Microsoft.Extensions.DependencyInjection;
    using Microsoft.Extensions.Logging;

    /// <summary>
    /// Executes preserved implementation metadata and aspect lifecycles in trimmed and native applications
    /// </summary>
    internal static partial class Program
    {
        /// <summary>
        /// Verifies compiled proxy behavior rather than treating successful native publication as sufficient
        /// </summary>
        /// <returns>Completion after metadata, lifecycle, cache and ownership checks</returns>
        private static async Task Main()
        {
            var state = new State();
            var services = new ServiceCollection();
            services.AddSingleton(state);
            services.AddSingleton<FeatureState>();
            services.AddSingleton<ILoggerFactory>(new VerificationLoggerFactory(state));
            services.EnableSimpleProxy(configuration => configuration
                .AddInterceptor<MarkerAttribute, MarkerAspect>()
                .AddInterceptor<CacheAttribute, CacheInterceptor>()
                .AddInterceptor<LogAttribute, LogInterceptor>()
                .AddInterceptor<DiagnosticsAttribute, DiagnosticsInterceptor>()
                .AddInterceptor<TraceAttribute, TracingInterceptor>()
                .AddGlobalAspect<AwaitedAspect>(site => site.IsAsynchronous && site.Method.DeclaringType != typeof(IFeatureContract)));
            services.AddScopedWithProxy<IOperations, Target>();
            services.AddScopedWithProxy<IGeneric<int>, GenericTarget<int>>();
            services.AddScopedWithProxy<ILibraryContract, ApplicationTarget>();
            services.AddScopedWithProxy<IFeatureContract, FeatureTarget>();
            await using (var provider = services.BuildServiceProvider())
            {
                await using (var scope = provider.CreateAsyncScope())
                {
                    var proxy = scope.ServiceProvider.GetRequiredService<IOperations>();
                    Require(proxy.Length("native") == 6, "Explicit implementation returned the wrong result");
                    Require(state.Annotation == "implementation", "Implementation annotation did not override the contract");
                    Require(state.TargetMethodName.EndsWith(".Length", StringComparison.Ordinal), "Explicit implementation metadata was lost");
                    Require(state.ParameterName == "value", "Parameter names were trimmed");
                    Require(state.LogEvents == 3, "Enabled logging and diagnostics did not emit structured events");
                    Require(proxy.Inherited(2) == 3 && state.Annotation == "override", "Virtual override metadata was not selected");
                    Require(proxy.Default(2) == 7, "Default interface dispatch failed");
                    Require(proxy.EchoGeneric(7) == 7 && state.GenericArgument == typeof(int), "Closed value-type method metadata failed");
                    Require(proxy.EchoGeneric("text") == "text" && state.GenericArgument == typeof(string), "Closed reference-type method metadata failed");
                    var nested = new Dictionary<int, (string, int?)[]> { [1] = new[] { ("value", (int?)2) } };
                    Require(ReferenceEquals(proxy.Nested(nested), nested), "Nested generic parameter metadata failed");
                    Require(scope.ServiceProvider.GetRequiredService<IGeneric<int>>().Echo(42) == 42, "Closed generic target metadata failed");
                    Require(scope.ServiceProvider.GetRequiredService<ILibraryContract>().Read() == 19 && state.Annotation == "application-target", "Cross-assembly implementation metadata failed");
                    var configuration = scope.ServiceProvider.GetRequiredService<SimpleProxyConfiguration>();
                    var libraryWrapper = LibraryTarget.Wrap(new ApplicationTarget(), scope.ServiceProvider, configuration);
                    Require(libraryWrapper.Read() == 19 && state.Annotation == "application-target", "Library wrapper could not resolve application implementation metadata");
                    var borrowedLibrary = Proxy.Create<ILibraryContract>(new LibraryTarget(), scope.ServiceProvider, configuration);
                    Require(borrowedLibrary.Read() == 11, "Referenced implementation metadata failed");
                    var borrowedValue = Proxy.Create<IGeneric<long>>(new ValueTarget(), scope.ServiceProvider, configuration);
                    Require(borrowedValue.Echo(43L) == 43L, "Boxed value target metadata failed");
                    proxy.Value = 9;
                    Require(proxy.Value == 9 && state.Annotation == "implementation-property", "Implementation property metadata failed");
                    proxy[1] = 12;
                    Require(proxy[1] == 12, "Indexer forwarding failed");
                    var raised = 0;
                    Action handler = () => { raised++; };
                    proxy.Changed += handler;
                    Require(state.Annotation == "implementation-event", "Implementation event metadata failed");
                    proxy.Raise();
                    proxy.Changed -= handler;
                    proxy.Raise();
                    Require(raised == 1, "Event accessors failed");
                    var value = 3;
                    var offset = 4;
                    proxy.Mutate(ref value, out var label, in offset);
                    Require(value == 7 && label == "changed", "Reference argument copy-back failed");
                    Require(proxy.Cached("key") == 1 && proxy.Cached("key") == 1 && state.CacheCalls == 1, "Proxy-local cache failed");
                    Require(await proxy.ReadAsync(8, CancellationToken.None) == 8, "Task interception failed");
                    Require(await proxy.ReadValueAsync(10) == 10, "ValueTask interception failed");
                    await proxy.RunAsync();
                    await proxy.RunValueAsync();
                    Require(state.AsyncBefore == 4 && state.AsyncFinally == 4, "Awaited lifecycle did not complete");
                    using (var cancellation = new CancellationTokenSource())
                    {
                        cancellation.Cancel();
                        try
                        {
                            await proxy.ReadAsync(8, cancellation.Token);
                            throw new InvalidOperationException("Cancellation was hidden");
                        }
                        catch (OperationCanceledException failure)
                        {
                            Require(failure.CancellationToken == cancellation.Token, "Cancellation identity changed");
                        }
                    }

                    try
                    {
                        await proxy.ReadValueAsync(-1);
                        throw new InvalidOperationException("Asynchronous failure was hidden");
                    }
                    catch (ApplicationException failure)
                    {
                        Require(ReferenceEquals(failure, state.Failure), "Asynchronous failure identity changed");
                    }

                    Require(state.AsyncBefore == 6 && state.AsyncFinally == 6, "Failure or cancellation skipped cleanup");
                    try
                    {
                        proxy.Length(string.Empty);
                        throw new InvalidOperationException("Parameter contract did not run");
                    }
                    catch (ArgumentException failure)
                    {
                        Require(failure.ParamName == "value", "Parameter contract lost its name");
                    }

                    try
                    {
                        proxy.Fail();
                        throw new InvalidOperationException("The target failure was hidden");
                    }
                    catch (ApplicationException failure)
                    {
                        Require(ReferenceEquals(failure, state.Failure), "Failure identity changed");
                    }
                    await VerifyFeaturesAsync(scope.ServiceProvider);
                }

                Require(state.Disposals == 1, "Owned target was not disposed exactly once");
            }

            Console.WriteLine("Native deployment checks passed: metadata, generics, accessors, contracts, cache, async hooks and ownership");
        }

        /// <summary>
        /// Stops verification at the first incorrect externally visible behavior
        /// </summary>
        /// <param name="condition">Expected outcome</param>
        /// <param name="message">Failure description</param>
        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>
        /// Exercises default implementations and inherited virtual dispatch
        /// </summary>
        public interface IBaseOperations
        {
            /// <summary>
            /// Applies the inherited target operation
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Target-adjusted value</returns>
            [Marker("base-contract")]
            int Inherited(int value);

            /// <summary>
            /// Retains a default interface implementation
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Input with the default offset</returns>
            int Default(int value) => value + 5;

            /// <summary>
            /// Gets or sets a target property
            /// </summary>
            [Marker("property")]
            int Value { get; set; }
        }

        /// <summary>
        /// Covers supported operation shapes without depending on a test runner or reflection-based discovery
        /// </summary>
        [GenerateProxy("NativeOperations")]
        public interface IOperations : IBaseOperations
        {
            /// <summary>
            /// Reads a required value through an explicit implementation
            /// </summary>
            /// <param name="value">Nonempty text</param>
            /// <returns>Text length</returns>
            [Marker("contract")]
            [Log(LogLevel.Information)]
            [Diagnostics]
            int Length([NotEmpty] string value);

            /// <summary>
            /// Retains closed generic method metadata for value and reference arguments
            /// </summary>
            /// <typeparam name="T">Closed argument type</typeparam>
            /// <param name="value">Value to return</param>
            /// <returns>Unchanged value</returns>
            [Marker("generic")]
            T EchoGeneric<T>(T value);

            /// <summary>
            /// Matches nested tuple, nullable, array and generic parameter signatures without MakeGenericType
            /// </summary>
            /// <typeparam name="T">Dictionary key type</typeparam>
            /// <param name="value">Nested reference value</param>
            /// <returns>Unchanged reference</returns>
            Dictionary<T, (string, int?)[]> Nested<T>(Dictionary<T, (string, int?)[]> value) where T : notnull;


            /// <summary>
            /// Gets or sets an indexed target value
            /// </summary>
            /// <param name="index">Index identity</param>
            /// <returns>Stored value</returns>
            int this[int index] { get; set; }

            /// <summary>
            /// Adds and removes target event handlers
            /// </summary>
            [Marker("event")]
            event Action Changed;

            /// <summary>
            /// Raises the target event
            /// </summary>
            void Raise();

            /// <summary>
            /// Copies reference argument changes back through the proxy
            /// </summary>
            /// <param name="value">Mutable input</param>
            /// <param name="label">Assigned text</param>
            /// <param name="offset">Readonly input</param>
            void Mutate(ref int value, out string label, in int offset);

            /// <summary>
            /// Caches successful values with generated argument storage
            /// </summary>
            /// <param name="key">Cache key</param>
            /// <returns>Target execution count</returns>
            [Cache(MillisecondsToExpire = 60000, MaximumEntries = 8)]
            int Cached([NotEmpty] string key);

            /// <summary>
            /// Completes a task after asynchronous hooks
            /// </summary>
            /// <param name="value">Input value</param>
            /// <param name="cancellationToken">Operation cancellation</param>
            /// <returns>Input value</returns>
            Task<int> ReadAsync(int value, CancellationToken cancellationToken);

            /// <summary>
            /// Completes a value task after asynchronous hooks
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Input value</returns>
            ValueTask<int> ReadValueAsync(int value);

            /// <summary>
            /// Completes a task without a logical result
            /// </summary>
            /// <returns>Operation completion</returns>
            Task RunAsync();

            /// <summary>
            /// Completes a value task without a logical result
            /// </summary>
            /// <returns>Operation completion</returns>
            ValueTask RunValueAsync();

            /// <summary>
            /// Propagates the original target failure
            /// </summary>
            /// <returns>No successful result</returns>
            [Marker("failure")]
            int Fail();
        }

        /// <summary>
        /// Exercises a closed generic service implementation
        /// </summary>
        /// <typeparam name="T">Closed service value</typeparam>
        public interface IGeneric<T>
        {
            /// <summary>
            /// Returns the supplied value
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged value</returns>
            T Echo(T value);
        }

        /// <summary>
        /// Supplies a non-public generic implementation resolved from a closed service registration
        /// </summary>
        /// <typeparam name="T">Closed service value</typeparam>
        private sealed class GenericTarget<T> : IGeneric<T>
        {
            /// <inheritdoc/>
            public T Echo(T value) => value;
        }

        /// <summary>
        /// Supplies an implementation invisible when the referenced library wrapper was generated
        /// </summary>
        private sealed class ApplicationTarget : ILibraryContract
        {
            /// <inheritdoc/>
            [Marker("application-target")]
            public int Read() => 19;
        }

        /// <summary>
        /// Exercises boxed value-type implementations without runtime interface maps
        /// </summary>
        private readonly struct ValueTarget : IGeneric<long>
        {
            /// <inheritdoc/>
            public long Echo(long value) => value;
        }

        /// <summary>
        /// Supplies base metadata overridden by the actual target
        /// </summary>
        private abstract class TargetBase : IBaseOperations
        {
            /// <summary>
            /// Returns the input from the base implementation
            /// </summary>
            /// <param name="value">Input value</param>
            /// <returns>Unchanged value</returns>
            [Marker("base")]
            public virtual int Inherited(int value) => value;

            /// <inheritdoc/>
            [Marker("base-property")]
            public virtual int Value { get; set; }
        }

        /// <summary>
        /// Supplies private, explicit, inherited and asynchronous operations to the generated proxy
        /// </summary>
        private sealed class Target : TargetBase, IOperations, IDisposable
        {
            private readonly State State;
            private readonly Dictionary<int, int> Values = new Dictionary<int, int>();

            /// <summary>
            /// Captures scope-owned verification state
            /// </summary>
            /// <param name="state">Observable operation state</param>
            public Target(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            [Marker("implementation")]
            int IOperations.Length(string value) => value.Length;

            /// <inheritdoc/>
            [Marker("override")]
            public override int Inherited(int value) => value + 1;

            /// <inheritdoc/>
            public T EchoGeneric<T>(T value) => value;

            /// <inheritdoc/>
            public Dictionary<T, (string, int?)[]> Nested<T>(Dictionary<T, (string, int?)[]> value) where T : notnull => value;

            /// <inheritdoc/>
            [Marker("implementation-property")]
            public override int Value { get; set; }

            /// <inheritdoc/>
            public int this[int index]
            {
                get => this.Values[index];
                set => this.Values[index] = value;
            }

            /// <inheritdoc/>
            [Marker("implementation-event")]
            public event Action? Changed;

            /// <inheritdoc/>
            public void Raise() => this.Changed?.Invoke();

            /// <inheritdoc/>
            public void Mutate(ref int value, out string label, in int offset)
            {
                value += offset;
                label = "changed";
            }

            /// <inheritdoc/>
            public int Cached(string key) => ++this.State.CacheCalls;

            /// <inheritdoc/>
            public async Task<int> ReadAsync(int value, CancellationToken cancellationToken)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                return value;
            }

            /// <inheritdoc/>
            public async ValueTask<int> ReadValueAsync(int value)
            {
                await Task.Yield();
                return value < 0 ? throw this.State.Failure : value;
            }

            /// <inheritdoc/>
            public Task RunAsync() => Task.CompletedTask;

            /// <inheritdoc/>
            public ValueTask RunValueAsync() => ValueTask.CompletedTask;

            /// <inheritdoc/>
            public int Fail() => throw this.State.Failure;

            /// <inheritdoc/>
            public void Dispose() => this.State.Disposals++;
        }

        /// <summary>
        /// Selects metadata observation at method and accessor boundaries
        /// </summary>
        [AttributeUsage(AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Event)]
        private sealed class MarkerAttribute : Attribute
        {
            /// <summary>
            /// Identifies the annotation declaration used by a binding
            /// </summary>
            /// <param name="name">Annotation identity</param>
            public MarkerAttribute(string name)
            {
                this.Name = name;
            }

            /// <summary>
            /// Gets the annotation identity
            /// </summary>
            public string Name { get; }

        }

        /// <summary>
        /// Reads rooted implementation, parameter and closed generic metadata from an actual invocation
        /// </summary>
        private sealed class MarkerAspect : MethodAspect
        {
            private readonly State State;

            /// <summary>
            /// Captures observable metadata state
            /// </summary>
            /// <param name="state">Verification observations</param>
            public MarkerAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override void Before<TArguments, TResult>(ref InvocationContext<TArguments, TResult> invocation)
            {
                this.State.Annotation = ((MarkerAttribute)invocation.GetOwningAttribute()!).Name;
                this.State.TargetMethodName = invocation.Site.TargetMethod.Name;
                this.State.ParameterName = invocation.Site.Parameters.Count == 0 ? string.Empty : invocation.Site.Parameters[0].Name!;
                var method = invocation.GetExecutingMethodInfo();

                if (method.IsGenericMethod)
                {
                    Require(!method.ContainsGenericParameters, "Generic invocation metadata remained open");
                    this.State.GenericArgument = method.GetGenericArguments()[0];
                }
            }
        }

        /// <summary>
        /// Exercises suspended hooks and invocation-local state through all task return shapes
        /// </summary>
        private sealed class AwaitedAspect : AsyncMethodAspect
        {
            private static readonly InvocationStateKey<bool> EntryKey = new InvocationStateKey<bool>();
            private readonly State State;

            /// <summary>
            /// Captures asynchronous lifecycle observations
            /// </summary>
            /// <param name="state">Verification state</param>
            public AwaitedAspect(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public override async ValueTask BeforeAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
                invocation.SetState(EntryKey, true);
                this.State.AsyncBefore++;
            }

            /// <inheritdoc/>
            public override async ValueTask FinallyAsync<TArguments, TResult>(AsyncInvocationContext<TArguments, TResult> invocation)
            {
                await Task.Yield();
                Require(invocation.TryGetState(EntryKey, out var entered) && entered, "Awaited invocation state was lost");
                this.State.AsyncFinally++;
            }
        }

        /// <summary>
        /// Enables the actual generated structured logging paths without console provider dependencies
        /// </summary>
        private sealed class VerificationLoggerFactory : ILoggerFactory, ILogger
        {
            private readonly State State;

            /// <summary>
            /// Captures structured event observations
            /// </summary>
            /// <param name="state">Verification observations</param>
            internal VerificationLoggerFactory(State state)
            {
                this.State = state;
            }

            /// <inheritdoc/>
            public ILogger CreateLogger(string categoryName) => this;

            /// <inheritdoc/>
            public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException("Verification uses its own logger");

            /// <inheritdoc/>
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            /// <inheritdoc/>
            public bool IsEnabled(LogLevel logLevel) => true;

            /// <inheritdoc/>
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                Require(!string.IsNullOrEmpty(formatter(state, exception)), "Structured log formatting failed");
                this.State.LogEvents++;
            }

            /// <inheritdoc/>
            public void Dispose()
            {
            }
        }

        /// <summary>
        /// Stores observations without relying on reflection-based test discovery or serialization
        /// </summary>
        private sealed class State
        {
            internal string Annotation = string.Empty;
            internal string TargetMethodName = string.Empty;
            internal string ParameterName = string.Empty;
            internal Type? GenericArgument;
            internal int LogEvents;
            internal int CacheCalls;
            internal int Disposals;
            internal int AsyncBefore;
            internal int AsyncFinally;
            internal readonly ApplicationException Failure = new ApplicationException("Expected native target failure");
        }
    }
}
