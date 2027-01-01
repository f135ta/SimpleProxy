namespace SampleApp
{
    using System.Threading;
    using System.Threading.Tasks;

    /// <summary>
    /// Provides ordinary target operations independent of aspect implementation
    /// </summary>
    internal sealed class TestClass : ITestClass
    {
        private int Counter;

        /// <inheritdoc/>
        public int GetNext() => Interlocked.Increment(ref this.Counter);

        /// <inheritdoc/>
        public async Task<int> GetLengthAsync(string text)
        {
            await Task.Yield();
            return text.Length;
        }

        /// <inheritdoc/>
        public ValueTask<int> GetLengthValueAsync(string text) => ValueTask.FromResult(text.Length);
    }
}
