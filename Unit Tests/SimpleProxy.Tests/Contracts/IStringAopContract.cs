namespace SimpleProxy.Tests.Contracts
{
    /// <summary>
    /// Declares an inherited signature with a distinct string result
    /// </summary>
    public interface IStringAopContract
    {
        /// <summary>
        /// Preserves input text
        /// </summary>
        /// <param name="value">Input text</param>
        /// <returns>Unchanged text</returns>
        string Convert(string value);
    }
}
