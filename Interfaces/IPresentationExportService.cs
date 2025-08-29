using PresentationExporter.Models;

namespace PresentationExporter.Interfaces
{
    /// <summary>
    /// Main orchestration service
    /// </summary>
    public interface IPresentationExportService
    {
        Task<byte[]> ExportPresentationAsync(ExportRequest request);
    }

}
