
namespace PresentationExporter.Models
{
    /// <summary>
    /// Represents a single slide in a presentation
    /// </summary>
    public class SlideData
    {
        public string Title { get; set; } = string.Empty;
        public List<string> Content { get; set; } = new();
        public SlideType Type { get; set; } = SlideType.TitleAndContent;
        public byte[]? ImageData { get; set; }
    }
}
