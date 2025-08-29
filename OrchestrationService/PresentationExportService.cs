using PresentationExporter.Exceptions;
using PresentationExporter.Interfaces;
using PresentationExporter.Models;


namespace PresentationExporter.OrchestrationService
{
    /// <summary>
    /// Main service that orchestrates the presentation export process
    /// </summary>
    public class PresentationExportService : IPresentationExportService
    {
        private readonly IDataRetrievalService _dataRetrievalService;
        private readonly IDataTransformationService _transformationService;
        private readonly IPresentationGenerationService _generationService;

        public PresentationExportService(
            IDataRetrievalService dataRetrievalService,
            IDataTransformationService transformationService,
            IPresentationGenerationService generationService)
        {
            _dataRetrievalService = dataRetrievalService ?? throw new ArgumentNullException(nameof(dataRetrievalService));
            _transformationService = transformationService ?? throw new ArgumentNullException(nameof(transformationService));
            _generationService = generationService ?? throw new ArgumentNullException(nameof(generationService));
        }

        public async Task<byte[]> ExportPresentationAsync(ExportRequest request)
        {
            if (request == null)
            {
                throw new PresentationExportException(
                    "Export request cannot be empty.",
                    ExceptionType.InvalidInput
                );
            }

            try
            {
                PresentationData presentationData;

                if (request.Format == InputFormat.Images)
                {
                    // 🔹 Only validate images in this mode
                    var images = await _dataRetrievalService.ValidateAndRetrieveImagesAsync(request.Images);

                    if (!images.Any())
                    {
                        throw new PresentationExportException(
                            "No valid images found to create presentation.",
                            ExceptionType.InvalidInput
                        );
                    }

                    presentationData = _transformationService.TransformImagesToPresentation(images);
                }
                else
                {
                    // 🔹 Validate content first
                    var content = await _dataRetrievalService.ValidateAndRetrieveContentAsync(request.Content);

                    // 🔹 Images are optional here
                    var images = await _dataRetrievalService.ValidateAndRetrieveImagesAsync(request.Images);

                    var contentPresentation = _transformationService.TransformToPresentation(content, request.Format);
                    var imagePresentation = images.Any()
                        ? _transformationService.TransformImagesToPresentation(images)
                        : null;

                    presentationData = _transformationService.CombinePresentations(contentPresentation, imagePresentation);
                }

                // Step 3: Generate presentation file
                return _generationService.GeneratePresentation(presentationData);
            }
            catch (PresentationExportException)
            {
                throw; // Re-throw custom exceptions
            }
            catch (Exception ex)
            {
                throw new PresentationExportException(
                    "An unexpected error occurred during export. Please try again.",
                    ex,
                    ExceptionType.DataProcessing
                );
            }
        }

    }

}
