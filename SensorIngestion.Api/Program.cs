using SensorIngestion.Application.Ingestion;
using SensorIngestion.Application.Rules;
using SensorIngestion.Application.Rules.Operators;
using SensorIngestion.Domain.Rules;
using SensorIngestion.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddSingleton<IRuleOperator, GreaterThanOperator>();
builder.Services.AddSingleton<IRuleOperator, GreaterThanOrEqualOperator>();
builder.Services.AddSingleton<IRuleOperator, LessThanOperator>();
builder.Services.AddSingleton<IRuleOperator, LessThanOrEqualOperator>();
builder.Services.AddSingleton<IRuleOperator, EqualOperator>();
builder.Services.AddSingleton<IRuleOperator, BetweenOperator>();
builder.Services.AddSingleton<IRuleOperator, SustainedAboveOperator>();

builder.Services.AddSingleton<RuleOperatorRegistry>();
builder.Services.AddSingleton<RuleEngine>();

builder.Services.AddSingleton<SensorReadingParser>();
builder.Services.AddScoped<ReadingIngestionService>();

builder.Services.AddControllers();

builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
