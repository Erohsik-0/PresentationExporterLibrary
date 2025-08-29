using PresentationExporter.DataRetrieval;
using PresentationExporter.DataTransformation;
using PresentationExporter.Interfaces;
using PresentationExporter.OrchestrationService;
using PresentationExporter.PresentationGeneration;
using Microsoft.Extensions.DependencyInjection;

namespace PresentationExporter.DependencyInjectionContainer
{
    /// <summary>
    /// Extension methods for dependency injection setup
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddPresentationExportServices(this IServiceCollection services)
        {
            services.AddScoped<IDataRetrievalService, DataRetrievalService>();
            services.AddScoped<IDataTransformationService, DataTransformationService>();
            services.AddScoped<IPresentationGenerationService, PresentationGenerationService>();
            services.AddScoped<IPresentationExportService, PresentationExportService>();

            return services;
        }
    }
}
