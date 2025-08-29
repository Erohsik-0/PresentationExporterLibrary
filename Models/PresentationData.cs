
namespace PresentationExporter.Models
{
    /// <summary>
    /// Represents the complete presentation structure
    /// </summary>
    public class PresentationData
    {
        public string Title { get; set; } = "Presentation";
        public List<SlideData> Slides { get; set; } = new();
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }

}
