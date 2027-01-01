#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Reflection;
    using System.Threading;

    /// <summary>
    /// Keeps asynchronous hook updates visible even when a hook suspends and then throws
    /// </summary>
    /// <typeparam name="TArguments">Generated argument storage</typeparam>
    /// <typeparam name="TResult">Logical operation result</typeparam>
    public sealed class AsyncInvocationContext<TArguments, TResult> where TArguments : struct, IInvocationArguments
    {
        internal InvocationContext<TArguments, TResult> Value;

        /// <summary>
        /// Initializes an isolated reference context only for operations with asynchronous aspects
        /// </summary>
        /// <param name="value">Typed invocation state shared by its awaited hooks</param>
        internal AsyncInvocationContext(InvocationContext<TArguments, TResult> value)
        {
            this.Value = value;
        }

        /// <summary>
        /// Gets cached operation metadata
        /// </summary>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public MethodSite Site => this.Value.Site;

        /// <summary>
        /// Gets or replaces the logical operation result
        /// </summary>
        public TResult Result
        {
            get => this.Value.Result;
            set => this.Value.Result = value;
        }

        /// <summary>
        /// Gets whether target execution was bypassed
        /// </summary>
        public bool IsBypassed => this.Value.IsBypassed;

        /// <summary>
        /// Gets the current failure
        /// </summary>
        public Exception? Exception => this.Value.Exception;

        /// <summary>
        /// Gets whether the current failure has been explicitly handled
        /// </summary>
        public bool IsExceptionHandled => this.Value.IsExceptionHandled;

        /// <summary>
        /// Gets the currently executing lifecycle stage
        /// </summary>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public InvocationStage Stage => this.Value.Stage;

        /// <summary>
        /// Gets the operation cancellation token
        /// </summary>
        public CancellationToken CancellationToken => this.Value.CancellationToken;

        /// <summary>
        /// Reads a typed argument
        /// </summary>
        /// <typeparam name="T">Requested argument type</typeparam>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Current argument value</returns>
        public T GetParameterValue<T>(int position) => this.Value.GetParameterValue<T>(position);

        /// <summary>
        /// Tests an argument for null without allocating a boxed value
        /// </summary>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Whether the current argument is null</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public bool IsParameterNull(int position) => this.Value.IsParameterNull(position);

        /// <summary>
        /// Finds the last argument declared with the requested type
        /// </summary>
        /// <typeparam name="T">Declared argument type</typeparam>
        /// <returns>Matching argument position or minus one</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public int GetParameterPosition<T>() => this.Value.GetParameterPosition<T>();

        /// <summary>
        /// Finds the last argument declared with a runtime metadata type
        /// </summary>
        /// <param name="parameterType">Declared parameter type</param>
        /// <returns>Matching argument position or minus one</returns>
        public int GetParameterPosition(Type parameterType) => this.Value.GetParameterPosition(parameterType);

        /// <summary>
        /// Finds a cached method annotation with implementation precedence
        /// </summary>
        /// <typeparam name="TAttribute">Requested annotation type</typeparam>
        /// <returns>Matching annotation or null</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public TAttribute? GetAttributeFromMethod<TAttribute>() where TAttribute : Attribute => this.Value.GetAttributeFromMethod<TAttribute>();

        /// <summary>
        /// Finds a cached parameter annotation with implementation precedence
        /// </summary>
        /// <typeparam name="TAttribute">Requested annotation type</typeparam>
        /// <param name="position">Zero-based parameter position</param>
        /// <returns>Matching annotation or null</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public TAttribute? GetAttributeFromParameter<TAttribute>(int position) where TAttribute : Attribute => this.Value.GetAttributeFromParameter<TAttribute>(position);

        /// <summary>
        /// Replaces a typed argument
        /// </summary>
        /// <typeparam name="T">Supplied argument type</typeparam>
        /// <param name="position">Zero-based argument position</param>
        /// <param name="value">Replacement value</param>
        public void SetParameterValue<T>(int position, T value)
        {
            this.Value.SetParameterValue(position, value);
        }

        /// <summary>
        /// Stores isolated state that remains available after suspension or failure
        /// </summary>
        /// <param name="name">State key</param>
        /// <param name="value">State value</param>
        public void SetTemporaryData(string name, object? value)
        {
            this.Value.SetTemporaryData(name, value);
        }

        /// <summary>
        /// Stores typed state that remains available after suspension or failure
        /// </summary>
        /// <typeparam name="T">Exact state type</typeparam>
        /// <param name="key">Reusable aspect-owned key</param>
        /// <param name="value">State value</param>
        public void SetState<T>(InvocationStateKey<T> key, T value) => this.Value.SetState(key, value);

        /// <summary>
        /// Reads typed invocation state without boxing
        /// </summary>
        /// <typeparam name="T">Exact state type</typeparam>
        /// <param name="key">Reusable aspect-owned key</param>
        /// <param name="value">State value when present</param>
        /// <returns>Whether this call contains the key</returns>
        public bool TryGetState<T>(InvocationStateKey<T> key, out T value) => this.Value.TryGetState(key, out value);

        /// <summary>
        /// Reads isolated per-call state
        /// </summary>
        /// <param name="name">State key</param>
        /// <returns>Stored state or null</returns>
        public object? GetTemporaryData(string name) => this.Value.GetTemporaryData(name);

        /// <summary>
        /// Gets the annotation selecting the current aspect
        /// </summary>
        /// <returns>Current annotation or null for a convention</returns>
        public Attribute? GetOwningAttribute() => this.Value.GetOwningAttribute();

        /// <summary>
        /// Gets the provider belonging to the actual proxy resolution scope
        /// </summary>
        /// <returns>Current service provider</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public IServiceProvider GetServiceProvider() => this.Value.GetServiceProvider();

        /// <summary>
        /// Gets the executing contract method
        /// </summary>
        /// <returns>Closed generic method metadata when applicable</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public MethodInfo GetExecutingMethodInfo() => this.Value.GetExecutingMethodInfo();

        /// <summary>
        /// Skips target execution while retaining completion and cleanup hooks
        /// </summary>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public void BypassInvocation()
        {
            this.Value.BypassInvocation();
        }

        /// <summary>
        /// Recovers a failure with a result
        /// </summary>
        /// <param name="result">Recovered operation result</param>
        public void HandleException(TResult result)
        {
            this.Value.HandleException(result);
        }

        /// <summary>
        /// Translates the failure propagated to the caller
        /// </summary>
        /// <param name="exception">Replacement failure</param>
        public void ReplaceException(Exception exception)
        {
            this.Value.ReplaceException(exception);
        }
    }
}
