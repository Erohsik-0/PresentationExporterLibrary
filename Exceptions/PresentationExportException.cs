
namespace PresentationExporter.Exceptions
{
    /// <summary>
    /// Custom exception for presentation export operations
    /// </summary>
    public class PresentationExportException : Exception
    {
        public string UserFriendlyMessage { get; }
        public ExceptionType ErrorType { get; }

        public PresentationExportException(string userFriendlyMessage, ExceptionType errorType)
            : base(userFriendlyMessage)
        {
            UserFriendlyMessage = userFriendlyMessage;
            ErrorType = errorType;
        }

        public PresentationExportException(string userFriendlyMessage, string technicalMessage, ExceptionType errorType)
            : base(technicalMessage)
        {
            UserFriendlyMessage = userFriendlyMessage;
            ErrorType = errorType;
        }

        public PresentationExportException(string userFriendlyMessage, Exception innerException, ExceptionType errorType)
            : base(userFriendlyMessage, innerException)
        {
            UserFriendlyMessage = userFriendlyMessage;
            ErrorType = errorType;
        }
    }

    /// <summary>
    /// Types of export exceptions
    /// </summary>
    public enum ExceptionType
    {
        InvalidInput,
        DataProcessing,
        FileGeneration,
        Configuration
    }

}
