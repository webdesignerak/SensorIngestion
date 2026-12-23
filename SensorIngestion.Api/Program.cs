using SensorIngestion.Api.HostedServices;
using SensorIngestion.Application.Aggregation;
using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Processing;
using SensorIngestion.Application.Rules;
using SensorIngestion.Application.Rules.Operators;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Add services to the container.

// Rule Operators
builder.Services.AddSingleton<IRuleOperator, GreaterThanOperator>();
builder.Services.AddSingleton<IRuleOperator, GreaterThanOrEqualOperator>();
builder.Services.AddSingleton<IRuleOperator, LessThanOperator>();
builder.Services.AddSingleton<IRuleOperator, LessThanOrEqualOperator>();
builder.Services.AddSingleton<IRuleOperator, EqualOperator>();
builder.Services.AddSingleton<IRuleOperator, BetweenOperator>();
builder.Services.AddSingleton<IRuleOperator, SustainedAboveOperator>();

builder.Services.AddSingleton<RuleOperatorRegistry>();
builder.Services.AddSingleton<RuleEngine>();

// Ingestion
builder.Services.AddSingleton<SensorReadingParser>();
builder.Services.AddScoped<ReadingIngestionService>();

// Processing
builder.Services.AddScoped<SensorProcessingService>();

// Aggregation
builder.Services.AddScoped<ReadingAggregationService>();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Initial processing
builder.Services.AddHostedService<InitialProcessingHostedService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
