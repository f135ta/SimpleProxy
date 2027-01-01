namespace SimpleProxy.Generators
{
    using System;

    /// <summary>
    /// Holds value-equatable output so unchanged interfaces reuse incremental generator results
    /// </summary>
    internal sealed class ProxySource : IEquatable<ProxySource>
    {
        /// <summary>
        /// Initializes generated source or an unsupported-signature diagnostic
        /// </summary>
        /// <param name="hint">Unique generated file hint</param>
        /// <param name="source">Generated source text</param>
        /// <param name="error">Unsupported contract explanation</param>
        /// <param name="typeKey">Namespace-qualified generated implementation prefix</param>
        internal ProxySource(string hint, string source, string? error = null, string typeKey = "")
        {
            this.Hint = hint;
            this.Source = source;
            this.Error = error;
            this.TypeKey = typeKey;
        }

        /// <summary>
        /// Gets the generated file hint
        /// </summary>
        internal string Hint { get; }

        /// <summary>
        /// Gets the generated source
        /// </summary>
        internal string Source { get; }

        /// <summary>
        /// Gets the unsupported contract explanation
        /// </summary>
        internal string? Error { get; }

        /// <summary>
        /// Gets the namespace-qualified generated implementation prefix
        /// </summary>
        internal string TypeKey { get; }

        /// <inheritdoc/>
        public bool Equals(ProxySource? other) => other != null && this.Hint == other.Hint && this.Source == other.Source && this.Error == other.Error && this.TypeKey == other.TypeKey;

        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is ProxySource other && this.Equals(other);

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(this.Hint) ^ StringComparer.Ordinal.GetHashCode(this.Source);
    }
}
