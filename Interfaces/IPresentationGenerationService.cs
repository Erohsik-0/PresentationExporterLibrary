using PresentationExporter.Models;


namespace PresentationExporter.Interfaces
{
    /// <summary>
    /// Service for generating presentation files
    /// </summary>
    public interface IPresentationGenerationService
    {
        byte[] GeneratePresentation(PresentationData presentationData);
    }

}
