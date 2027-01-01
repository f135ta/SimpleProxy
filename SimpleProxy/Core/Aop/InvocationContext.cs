#nullable enable
namespace SimpleProxy.Core.Aop
{
    using Interfaces;
    using System;
    using System.Collections.Generic;
    using System.Reflection;
    using System.Threading;

    /// <summary>
    /// Holds typed mutable state for one invocation without allocating an invocation object
    /// </summary>
    /// <typeparam name="TArguments">Generated argument storage</typeparam>
    /// <typeparam name="TResult">Logical operation result</typeparam>
    public partial struct InvocationContext<TArguments, TResult> where TArguments : struct, IInvocationArguments
    {
        private readonly AspectPlan Plan;
        internal readonly AspectScope Scope;
        private readonly MethodInfo? ClosedMethod;
        private object? TemporaryData;
        private long InlineState;
        private TResult ResultValue;
        private bool ResultWasChanged;
        internal TArguments Arguments;
        internal Attribute? Attribute;
        internal int EnteredCount;

        /// <summary>
        /// Initializes isolated typed state for a generated operation
        /// </summary>
        /// <param name="plan">Bound aspects and cached metadata</param>
        /// <param name="scope">Proxy-local activation and ownership state</param>
        /// <param name="arguments">Current generated arguments</param>
        /// <param name="closedMethod">Closed generic method metadata when needed</param>
        internal InvocationContext(AspectPlan plan, AspectScope scope, TArguments arguments, MethodInfo? closedMethod = null)
        {
            this = default;
            // No logical result exists until target completion or an explicit aspect override
            this.ResultValue = default!;
            this.Plan = plan;
            this.Scope = scope;
            this.Arguments = arguments;
            this.ClosedMethod = closedMethod;
        }

        /// <summary>
        /// Gets cached operation metadata
        /// </summary>
        public readonly MethodSite Site => this.Plan.Site;

        /// <summary>
        /// Gets or replaces the logical result independently of its task return shape
        /// </summary>
        public TResult Result
        {
            readonly get => this.ResultValue;
            set
            {
                if (this.Stage == InvocationStage.Finally)
                {
                    throw new InvalidOperationException("Operation results cannot be changed during cleanup");
                }

                this.ResultValue = value;
                this.ResultWasChanged = true;
            }
        }

        /// <summary>
        /// Gets whether an aspect explicitly changed the result
        /// </summary>
        // Keep this flag beside the other invocation fields to preserve the existing struct layout
        // ReSharper disable once ConvertToAutoPropertyWithPrivateSetter
        internal readonly bool IsResultChanged => this.ResultWasChanged;

        /// <summary>
        /// Gets whether the target invocation has been bypassed
        /// </summary>
        public bool IsBypassed { get; private set; }

        /// <summary>
        /// Gets the current failure or a translated failure
        /// </summary>
        public Exception? Exception { get; private set; }

        /// <summary>
        /// Gets whether an exception hook recovered with a result
        /// </summary>
        public bool IsExceptionHandled { get; private set; }

        /// <summary>
        /// Gets the lifecycle stage currently executing
        /// </summary>
        public InvocationStage Stage { get; internal set; }

        /// <summary>
        /// Gets the operation cancellation token when one is declared
        /// </summary>
        public CancellationToken CancellationToken => this.Site.CancellationTokenIndex < 0 ? CancellationToken.None : this.Arguments.Get<CancellationToken>(this.Site.CancellationTokenIndex);

        /// <summary>
        /// Reads an argument without boxing when the requested type matches its storage
        /// </summary>
        /// <typeparam name="T">Requested argument type</typeparam>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Current argument value</returns>
        public T GetParameterValue<T>(int position) => this.Arguments.Get<T>(position);

        /// <summary>
        /// Gets the closed declared type from generated argument storage without rediscovering reflection metadata
        /// </summary>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Declared argument type for this call</returns>
        public Type GetParameterType(int position) => this.Arguments.GetArgumentType(position);

        /// <summary>
        /// Tests an argument for null without allocating a boxed value
        /// </summary>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Whether the current argument is null</returns>
        public bool IsParameterNull(int position) => this.Arguments.IsNull(position);

        /// <summary>
        /// Gets an opaque proxy-local identity for isolating aspect-owned resources
        /// </summary>
        /// <returns>Identity shared by operations on this proxy only</returns>
        public readonly object GetProxyIdentity() => this.Scope;

        /// <summary>
        /// Replaces an argument before or after the target call
        /// </summary>
        /// <typeparam name="T">Supplied argument type</typeparam>
        /// <param name="position">Zero-based argument position</param>
        /// <param name="value">Replacement value</param>
        public void SetParameterValue<T>(int position, T value)
        {
            this.Arguments.Set(position, value);
        }

        /// <summary>
        /// Finds the last argument declared with the requested type
        /// </summary>
        /// <typeparam name="T">Declared argument type to find</typeparam>
        /// <returns>Position of the matching argument or minus one</returns>
        public int GetParameterPosition<T>()
        {
            for (var index = this.Arguments.Count - 1; index >= 0; index--)
            {
                if (this.Arguments.GetArgumentType(index) == typeof(T))
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Finds the last argument declared with a runtime metadata type
        /// </summary>
        /// <param name="parameterType">Declared parameter type</param>
        /// <returns>Matching argument position or minus one</returns>
        public int GetParameterPosition(Type parameterType)
        {
            ArgumentNullException.ThrowIfNull(parameterType);
            for (var index = this.Arguments.Count - 1; index >= 0; index--)
            {
                if (this.Arguments.GetArgumentType(index) == parameterType)
                {
                    return index;
                }
            }

            return -1;
        }

        /// <summary>
        /// Stores per-call data and lazily creates storage only when an aspect needs it
        /// </summary>
        /// <param name="name">Key identifying the value</param>
        /// <param name="value">Value to store or replace</param>
        public void SetTemporaryData(string name, object? value)
        {
            var storage = this.GetStateDictionary();

            lock (storage)
            {
                storage[name] = value;
            }
        }

        /// <summary>
        /// Reads previously stored per-call state
        /// </summary>
        /// <param name="name">Key identifying the value</param>
        /// <returns>Stored value or null</returns>
        public readonly object? GetTemporaryData(string name)
        {
            var storage = Volatile.Read(in this.TemporaryData);

            if (storage is not Dictionary<object, object?> dictionary)
            {
                return null;
            }

            lock (dictionary)
            {
                return dictionary.TryGetValue(name, out var value) ? value : null;
            }
        }

        /// <summary>
        /// Gets the immutable annotation selecting the current aspect
        /// </summary>
        /// <returns>Current binding attribute or null for a convention-based aspect</returns>
        public readonly Attribute? GetOwningAttribute() => this.Attribute;

        /// <summary>
        /// Finds a cached method attribute with implementation precedence
        /// </summary>
        /// <typeparam name="TAttribute">Attribute type to find</typeparam>
        /// <returns>Matching attribute or null</returns>
        public readonly TAttribute? GetAttributeFromMethod<TAttribute>() where TAttribute : Attribute => this.Site.GetAttribute<TAttribute>();

        /// <summary>
        /// Finds a cached parameter attribute with implementation precedence
        /// </summary>
        /// <typeparam name="TAttribute">Attribute type to find</typeparam>
        /// <param name="position">Zero-based argument position</param>
        /// <returns>Matching attribute or null</returns>
        public readonly TAttribute? GetAttributeFromParameter<TAttribute>(int position) where TAttribute : Attribute => this.Site.GetParameterAttribute<TAttribute>(position);

        /// <summary>
        /// Gets the provider belonging to the proxy resolution scope
        /// </summary>
        /// <returns>Current proxy service provider</returns>
        public readonly IServiceProvider GetServiceProvider() => this.Scope.Services;

        /// <summary>
        /// Gets the closed operation metadata when the call is generic
        /// </summary>
        /// <returns>Contract method for the executing operation</returns>
        public readonly MethodInfo GetExecutingMethodInfo() => this.ClosedMethod ?? this.Site.Method;

        /// <summary>
        /// Gets the current operation name
        /// </summary>
        /// <returns>Contract method name</returns>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public readonly string GetExecutingMethodName() => this.Site.Name;

        /// <summary>
        /// Skips target execution while retaining the normal completion and cleanup hooks
        /// </summary>
        public void BypassInvocation()
        {
            this.IsBypassed = true;
        }

        /// <summary>
        /// Replaces the logical operation result
        /// </summary>
        /// <param name="result">Replacement result</param>
        // Public aspect hooks remain available to separately compiled consumer aspects
        // ReSharper disable once UnusedMember.Global
        public void OverrideMethodReturnValue(TResult result)
        {
            this.Result = result;
        }

        /// <summary>
        /// Recovers a failure with a replacement result
        /// </summary>
        /// <param name="result">Recovered result returned to the caller</param>
        public void HandleException(TResult result)
        {
            this.Result = result;
            this.IsExceptionHandled = true;
        }

        /// <summary>
        /// Translates the failure that will be propagated to the caller
        /// </summary>
        /// <param name="exception">Replacement failure</param>
        public void ReplaceException(Exception exception)
        {
            ArgumentNullException.ThrowIfNull(exception);
            this.Exception = exception;
            this.IsExceptionHandled = false;
        }

        /// <summary>
        /// Records a target result without marking it as an aspect override
        /// </summary>
        /// <param name="result">Result supplied by the target</param>
        internal void SetTargetResult(TResult result)
        {
            this.ResultValue = result;
            this.ResultWasChanged = false;
        }

        /// <summary>
        /// Records a failure before running exception hooks
        /// </summary>
        /// <param name="exception">Failure raised by the operation</param>
        internal void SetException(Exception exception)
        {
            this.Exception = exception;
            this.IsExceptionHandled = false;
            this.Stage = InvocationStage.Exception;
        }
    }
}
