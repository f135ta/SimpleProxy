#nullable enable

namespace SimpleProxy.Tests.Contracts
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;
    using Core.Generation;

    /// <summary>
    /// Exercises language shapes beyond ordinary forwarding methods
    /// </summary>
    [GenerateProxy("AdvancedProxy")]
    // Different return types intentionally verify dispatch through each declaring interface
    // ReSharper disable once PossibleInterfaceMemberAmbiguity
    public interface IAdvancedAopContract : IIntegerAopContract, IStringAopContract
    {
        /// <summary>
        /// Gets or sets a nullable name
        /// </summary>
        string? Name { get; set; }

        /// <summary>
        /// Gets or sets an indexed nullable value
        /// </summary>
        /// <param name="index">Value index</param>
        /// <returns>Indexed value</returns>
        string? this[int index] { get; set; }

        /// <summary>
        /// Reports raised values
        /// </summary>
        event Action<int>? Changed;

        /// <summary>
        /// Raises the target event
        /// </summary>
        /// <param name="value">Event value</param>
        void Raise(int value);

        /// <summary>
        /// Preserves an unconstrained nullable generic value
        /// </summary>
        /// <typeparam name="T">Value type</typeparam>
        /// <param name="value">Supplied value</param>
        /// <returns>Unchanged value</returns>
        T? Maybe<T>(T? value);

        /// <summary>
        /// Preserves a nullable reference constrained generic value
        /// </summary>
        /// <typeparam name="T">Reference type</typeparam>
        /// <param name="value">Supplied value</param>
        /// <returns>Unchanged value</returns>
        T? Reference<T>(T? value) where T : class;

        /// <summary>
        /// Returns a generic completed task
        /// </summary>
        /// <typeparam name="TTarget">Logical result type</typeparam>
        /// <param name="value">Supplied value</param>
        /// <returns>Unchanged value</returns>
        Task<TTarget> GenericAsync<TTarget>(TTarget value) where TTarget : notnull;

        /// <summary>
        /// Preserves nested generic and array parameter metadata
        /// </summary>
        /// <typeparam name="T">Element type</typeparam>
        /// <param name="values">Supplied array collection</param>
        /// <returns>Unchanged collection</returns>
        List<T[]> Nested<T>(List<T[]> values) where T : struct;

        /// <summary>
        /// Creates a constrained reference type
        /// </summary>
        /// <typeparam name="T">Constructible reference type</typeparam>
        /// <returns>New instance</returns>
        T Create<T>() where T : class, new();

        /// <summary>
        /// Updates reference arguments using a readonly offset
        /// </summary>
        /// <param name="value">Updated number</param>
        /// <param name="text">Updated text</param>
        /// <param name="offset">Readonly addition</param>
        void Change(ref int value, out string text, in int offset);

        /// <summary>
        /// Mutates reference arguments before throwing
        /// </summary>
        /// <param name="value">Updated number</param>
        /// <param name="text">Updated text</param>
        void ChangeThenFail(ref int value, out string text);

        /// <summary>
        /// Uses a default interface implementation
        /// </summary>
        /// <param name="value">Input number</param>
        /// <returns>Input plus two</returns>
        int Default(int value) => value + 2;
    }
}
