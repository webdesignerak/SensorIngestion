using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SensorIngestion.Application.Abstractions;
using SensorIngestion.Infrastructure.Files;
using SensorIngestion.Infrastructure.Persistence;
using SensorIngestion.Infrastructure.Persistence.Repositories;

namespace SensorIngestion.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("SensorIngestion");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Connection string 'SensorIngestion' was not found.");
        }

        services.AddDbContext<SensorIngestionDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddScoped<
            IProcessingResultRepository,
            ProcessingResultRepository>();

        services.AddScoped<
            IReadingLineReader,
            JsonLinesReadingReader>();

        services.AddScoped<
            IRuleDefinitionReader,
            JsonRuleDefinitionReader>();

        services.AddScoped<
            IReadingAggregationRepository,
            ReadingAggregationRepository>();

        return services;
    }
}