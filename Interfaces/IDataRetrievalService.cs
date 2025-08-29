
namespace PresentationExporter.Interfaces
{
    /// <summary>
    /// Service for retrieving and validating raw data
    /// </summary>
    public interface IDataRetrievalService
    {
        Task<string> ValidateAndRetrieveContentAsync(string content);
        Task<List<byte[]>> ValidateAndRetrieveImagesAsync(List<byte[]>? images);
    }

}
