using PresentationExporter.Exceptions;
using PresentationExporter.Interfaces;
using PresentationExporter.Models;
using System.Text.Json;

namespace PresentationExporter.DataTransformation
{
    /// <summary>
    /// Handles transformation of raw data into presentation models
    /// </summary>
    public class DataTransformationService : IDataTransformationService
    {
        public PresentationData TransformToPresentation(string content, InputFormat format)
        {
            try
            {
                var slides = format switch
                {
                    InputFormat.PlainText => ParsePlainText(content),
                    InputFormat.Json => ParseJson(content),
                    InputFormat.CosmosJson => ParseCosmosJson(content),
                    _ => throw new PresentationExportException(
                        "The selected format is not supported. Please choose a valid format.",
                        ExceptionType.InvalidInput)
                };

                if (!slides.Any())
                {
                    throw new PresentationExportException(
                        "No valid slides could be created from the provided content.",
                        ExceptionType.DataProcessing
                    );
                }

                return new PresentationData { Slides = slides };
            }
            catch (JsonException ex)
            {
                throw new PresentationExportException(
                    "The JSON data provided is not valid. Please check the format and try again.",
                    ex,
                    ExceptionType.InvalidInput
                );
            }
            catch (PresentationExportException)
            {
                throw; // Re-throw our custom exceptions
            }
            catch (Exception ex)
            {
                throw new PresentationExportException(
                    "An error occurred while processing the data.",
                    ex.Message,
                    ExceptionType.DataProcessing
                );
            }
        }

        // Used to transform images to presentation slides
        public PresentationData TransformImagesToPresentation(List<byte[]> images)
        {
            var slides = images.Select(imageData => new SlideData
            {
                Type = SlideType.ImageOnly,
                ImageData = imageData,
                Title = "Image Slide"
            }).ToList();

            return new PresentationData { Slides = slides };
        }

        // Combines content and image presentations into one
        public PresentationData CombinePresentations(PresentationData contentPresentation, PresentationData? imagePresentation)
        {
            var combinedSlides = new List<SlideData>(contentPresentation.Slides);

            if (imagePresentation?.Slides.Any() == true)
            {
                combinedSlides.AddRange(imagePresentation.Slides);
            }

            return new PresentationData
            {
                Title = contentPresentation.Title,
                Slides = combinedSlides,
                CreatedAt = contentPresentation.CreatedAt
            };
        }

        /// <summary>
        /// Parsing methods for different input formats
        /// </summary>
        private List<SlideData> ParsePlainText(string text)
        {
            var slides = new List<SlideData>();
            string? currentTitle = null;
            var currentLines = new List<string>();

            var lines = text.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);

            foreach (var line in lines)
            {
                if (line.Trim().StartsWith("#"))
                {
                    if (currentTitle != null)
                    {
                        slides.Add(new SlideData
                        {
                            Title = currentTitle,
                            Content = new List<string>(currentLines)
                        });
                        currentLines.Clear();
                    }
                    currentTitle = line.TrimStart('#').Trim();
                }
                else if (!string.IsNullOrWhiteSpace(line))
                {
                    currentLines.Add(line.Trim());
                }
            }

            if (currentTitle != null)
            {
                slides.Add(new SlideData
                {
                    Title = currentTitle,
                    Content = currentLines
                });
            }

            return slides;
        }

        private List<SlideData> ParseJson(string json)
        {
            using var document = JsonDocument.Parse(json);

            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                throw new PresentationExportException(
                    "JSON data must be an array of slide objects.",
                    ExceptionType.InvalidInput
                );
            }

            var slides = new List<SlideData>();

            foreach (var element in document.RootElement.EnumerateArray())
            {
                var slide = new SlideData { Title = "Untitled Slide" };

                foreach (var property in element.EnumerateObject())
                {
                    if (property.NameEquals("title"))
                    {
                        slide.Title = property.Value.ToString() ?? slide.Title;
                    }
                    else
                    {
                        slide.Content.Add($"{property.Name}: {ConvertJsonElement(property.Value)}");
                    }
                }

                slides.Add(slide);
            }

            return slides;
        }

        private List<SlideData> ParseCosmosJson(string json)
        {
            using var document = JsonDocument.Parse(json);

            if (!document.RootElement.TryGetProperty("Documents", out var documentsElement) ||
                documentsElement.ValueKind != JsonValueKind.Array)
            {
                throw new PresentationExportException(
                    "Cosmos JSON must contain a 'Documents' array.",
                    ExceptionType.InvalidInput
                );
            }

            var slides = new List<SlideData>();

            foreach (var doc in documentsElement.EnumerateArray())
            {
                var slide = new SlideData();

                // Try to get title from Name or id
                if (doc.TryGetProperty("Name", out var nameProperty))
                {
                    slide.Title = nameProperty.GetString() ?? "Untitled Document";
                }
                else if (doc.TryGetProperty("id", out var idProperty))
                {
                    slide.Title = idProperty.GetString() ?? "Untitled Document";
                }
                else
                {
                    slide.Title = "Untitled Document";
                }

                // Add all other properties as content
                var content = doc.EnumerateObject()
                    .Where(p => !p.Name.Equals("Name", StringComparison.OrdinalIgnoreCase) &&
                               !p.Name.Equals("id", StringComparison.OrdinalIgnoreCase) &&
                               !p.Name.StartsWith("_"))
                    .Select(p => $"{p.Name}: {ConvertJsonElement(p.Value)}")
                    .ToList();

                slide.Content = content;
                slides.Add(slide);
            }

            return slides;
        }


        // Helper to convert JsonElement to string representation
        private string ConvertJsonElement(JsonElement element)
        {
            return element.ValueKind switch
            {
                JsonValueKind.Object => "{ " + string.Join(", ",
                    element.EnumerateObject().Select(p => $"\"{p.Name}\": {ConvertJsonElement(p.Value)}")) + " }",
                JsonValueKind.Array => "[ " + string.Join(", ",
                    element.EnumerateArray().Select(ConvertJsonElement)) + " ]",
                JsonValueKind.String => element.GetString() ?? "",
                _ => element.GetRawText()
            };
        }
    }

}
