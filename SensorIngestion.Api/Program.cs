using SensorIngestion.Application.Rules;
using SensorIngestion.Application.Rules.Operators;
using SensorIngestion.Domain.Rules;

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

builder.Services.AddControllers();

var app = builder.Build();

// Configure the HTTP request pipeline.

app.UseAuthorization();

app.MapControllers();

app.Run();
