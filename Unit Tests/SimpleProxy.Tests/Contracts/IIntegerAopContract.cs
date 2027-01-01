namespace SimpleProxy.Tests.Contracts
{
    /// <summary>
    /// Declares an inherited signature with an integer result
    /// </summary>
    public interface IIntegerAopContract
    {
        /// <summary>
        /// Converts input text to its length
        /// </summary>
        /// <param name="value">Input text</param>
        /// <returns>Text length</returns>
        int Convert(string value);
    }
}
