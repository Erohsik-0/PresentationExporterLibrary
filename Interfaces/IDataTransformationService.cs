using PresentationExporter.Models;


namespace PresentationExporter.Interfaces
{
    /// <summary>
    /// Service for transforming raw data into presentation models
    /// </summary>
    public interface IDataTransformationService
    {
        PresentationData TransformToPresentation(string content, InputFormat format);
        PresentationData TransformImagesToPresentation(List<byte[]> images);
        PresentationData CombinePresentations(PresentationData contentPresentation, PresentationData? imagePresentation);
    }
}
