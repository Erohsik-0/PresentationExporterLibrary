using PresentationExporter.Exceptions;
using PresentationExporter.Interfaces;


namespace PresentationExporter.DataRetrieval
{
    /// <summary>
    /// Handles data validation and retrieval
    /// </summary>
    public class DataRetrievalService : IDataRetrievalService
    {
        public async Task<string> ValidateAndRetrieveContentAsync(string content)
        {
            if (string.IsNullOrWhiteSpace(content))
            {
                throw new PresentationExportException(
                    "Content cannot be empty. Please provide valid data for the presentation.",
                    ExceptionType.InvalidInput
                );
            }

            // Simulate async operation - could be reading from file, database, etc.
            await Task.CompletedTask;

            return content.Trim();
        }

        public async Task<List<byte[]>> ValidateAndRetrieveImagesAsync(List<byte[]>? images)
        {
            await Task.CompletedTask;

            if (images == null)
                return new List<byte[]>();

            var validImages = new List<byte[]>();
            foreach (var image in images)
            {
                if (image != null && image.Length > 0)
                {
                    // Additional validation could be added here (file type, size, etc.)
                    validImages.Add(image);
                }
            }

            return validImages;
        }
    }

}
