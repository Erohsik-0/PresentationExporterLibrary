
namespace PresentationExporter.Models
{
    /// <summary>
    /// Export request model
    /// </summary>
    public class ExportRequest
    {
        public string Content { get; set; } = string.Empty;
        public InputFormat Format { get; set; }
        public List<byte[]>? Images { get; set; }
    }

}
