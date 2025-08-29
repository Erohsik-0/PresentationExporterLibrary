using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Presentation;
using A = DocumentFormat.OpenXml.Drawing;
using PresentationExporter.Exceptions;
using PresentationExporter.Interfaces;
using PresentationExporter.Models;

namespace PresentationExporter.PresentationGeneration
{
    /// <summary>
    /// Orchestrates presentation generation using FileFormat for creation
    /// and OpenXML SDK for formatting/content
    /// </summary>
    public class PresentationGenerationService : IPresentationGenerationService
    {
        private readonly FileFormatPresentationService _fileFormatService;
        private readonly OpenXmlFormattingService _openXmlService;

        public PresentationGenerationService()
        {
            _fileFormatService = new FileFormatPresentationService();
            _openXmlService = new OpenXmlFormattingService();
        }

        public byte[] GeneratePresentation(PresentationData presentationData)
        {
            if (presentationData?.Slides == null || !presentationData.Slides.Any())
            {
                throw new PresentationExportException(
                    "No slides available to generate presentation.",
                    ExceptionType.DataProcessing
                );
            }

            // Temp file
            var tempFilePath = Path.GetTempFileName();
            var pptxFilePath = Path.ChangeExtension(tempFilePath, ".pptx");

            try
            {
                // Step 1: Create valid PPTX shell using FileFormat
                _fileFormatService.CreatePresentation(pptxFilePath, presentationData.Slides.Count);

                // Step 2: Apply content/formatting using OpenXML
                _openXmlService.ApplyContent(pptxFilePath, presentationData);

                return File.ReadAllBytes(pptxFilePath);
            }
            catch (Exception ex)
            {
                throw new PresentationExportException(
                    "An error occurred while generating the presentation file.",
                    ex,
                    ExceptionType.FileGeneration
                );
            }
            finally
            {
                CleanupTempFiles(tempFilePath, pptxFilePath);
            }
        }

        private void CleanupTempFiles(string tempFilePath, string pptxFilePath)
        {
            var filesToClean = new[] { tempFilePath, pptxFilePath };
            foreach (var filePath in filesToClean)
            {
                if (File.Exists(filePath))
                {
                    try { File.Delete(filePath); }
                    catch { /* ignore */ }
                }
            }
        }
    }

    /// <summary>
    /// Handles presentation creation using FileFormat.Slides
    /// </summary>
    internal class FileFormatPresentationService
    {
        public void CreatePresentation(string filePath, int slideCount)
        {
            var presentation = FileFormat.Slides.Presentation.Create(filePath);
            
            for (int i = 0; i < slideCount; i++)
            {
                presentation.AppendSlide(new FileFormat.Slides.Slide());
            }

            //Concurrency access is handled internally by the library
            presentation.Save();
            presentation.close();
            
        }
    }

    /// <summary>
    /// Handles content/formatting using OpenXML SDK
    /// </summary>
    internal class OpenXmlFormattingService
    {
        private const int SLIDE_WIDTH_EMU = 12192000;
        private const int SLIDE_HEIGHT_EMU = 6858000;
        private const int TITLE_HEIGHT_EMU = 1371600;
        private const int CONTENT_LINE_HEIGHT_EMU = 548640;
        private const int LEFT_MARGIN_EMU = 685800;
        private const int TOP_MARGIN_EMU = 457200;

        public void ApplyContent(string filePath, PresentationData presentationData)
        {
            using (var doc = PresentationDocument.Open(filePath, true))
            {
                var slideParts = doc.PresentationPart.SlideParts.ToList();

                for (int i = 0; i < presentationData.Slides.Count; i++)
                {
                    var slideData = presentationData.Slides[i];
                    var slidePart = slideParts[i];
                    var shapeTree = slidePart.Slide.CommonSlideData.ShapeTree;

                    if (slideData.Type == SlideType.ImageOnly && slideData.ImageData != null)
                    {
                        AddImageContent(slidePart, slideData);
                    }
                    else
                    {
                        AddTextContent(shapeTree, slideData);
                    }

                    slidePart.Slide.Save();
                }

                doc.PresentationPart.Presentation.Save();
            }
        }

        private void AddTextContent(ShapeTree shapeTree, SlideData slideData)
        {
            // Title
            if (!string.IsNullOrEmpty(slideData.Title))
            {
                var titleShape = CreateTextShape(
                    slideData.Title,
                    32, true,
                    LEFT_MARGIN_EMU, TOP_MARGIN_EMU,
                    SLIDE_WIDTH_EMU - (LEFT_MARGIN_EMU * 2),
                    TITLE_HEIGHT_EMU
                );
                shapeTree.Append(titleShape);
            }

            // Content lines
            if (slideData.Content != null && slideData.Content.Any())
            {
                int offsetY = TOP_MARGIN_EMU + TITLE_HEIGHT_EMU + 200000;

                foreach (var contentLine in slideData.Content)
                {
                    if (string.IsNullOrWhiteSpace(contentLine)) continue;

                    var bulletShape = CreateTextShape(
                        "• " + contentLine,
                        18, false,
                        LEFT_MARGIN_EMU + 200000,
                        offsetY,
                        SLIDE_WIDTH_EMU - (LEFT_MARGIN_EMU * 2) - 200000,
                        CONTENT_LINE_HEIGHT_EMU
                    );
                    shapeTree.Append(bulletShape);
                    offsetY += CONTENT_LINE_HEIGHT_EMU;
                }
            }
        }

        private void AddImageContent(SlidePart slidePart, SlideData slideData)
        {
            var shapeTree = slidePart.Slide.CommonSlideData.ShapeTree;
            var imagePart = slidePart.AddImagePart(ImagePartType.Jpeg);

            using (var stream = new MemoryStream(slideData.ImageData))
            {
                imagePart.FeedData(stream);
            }

            var picture = new Picture(
                new NonVisualPictureProperties(
                    new NonVisualDrawingProperties() { Id = (UInt32)1, Name = "Picture" },
                    new NonVisualPictureDrawingProperties(new A.PictureLocks() { NoChangeAspect = true }),
                    new ApplicationNonVisualDrawingProperties()
                ),
                new BlipFill(
                    new A.Blip() { Embed = slidePart.GetIdOfPart(imagePart) },
                    new A.Stretch(new A.FillRectangle())
                ),
                new ShapeProperties(
                    new A.Transform2D(
                        new A.Offset() { X = 0, Y = 0 },
                        new A.Extents() { Cx = SLIDE_WIDTH_EMU, Cy = SLIDE_HEIGHT_EMU }
                    ),
                    new A.PresetGeometry(new A.AdjustValueList()) { Preset = A.ShapeTypeValues.Rectangle }
                )
            );

            shapeTree.Append(picture);
        }

        private Shape CreateTextShape(string text, int fontSize, bool bold,
            int x, int y, int width, int height)
        {
            var shape = new Shape(
                new NonVisualShapeProperties(
                    new NonVisualDrawingProperties() { Id = (UInt32Value)1U, Name = "TextBox" },
                    new NonVisualShapeDrawingProperties(new A.ShapeLocks() { NoGrouping = true }),
                    new ApplicationNonVisualDrawingProperties()
                ),
                new ShapeProperties(
                    new A.Transform2D(
                        new A.Offset() { X = x, Y = y },
                        new A.Extents() { Cx = width, Cy = height })
                ),
                new TextBody(
                    new A.BodyProperties(),
                    new A.ListStyle(),
                    new A.Paragraph(
                        new A.ParagraphProperties()
                        {
                            Alignment = A.TextAlignmentTypeValues.Left
                        },
                        new A.Run(
                            new A.RunProperties() { FontSize = fontSize * 100, Bold = bold },
                            new A.Text(text)
                        )
                    )
                )
            );

            return shape;
        }
    }
}
