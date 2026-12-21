using DamageAssessmentApi.Data;
using DamageAssessmentApi.Services;
using DamageAssessmentApi.Validator;
using Microsoft.EntityFrameworkCore;
using Npgsql;
// Load .env from current or parent directories
DotNetEnv.Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);
var baseConnection = builder.Configuration
    .GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "DefaultConnection is missing.");

var password = Environment.GetEnvironmentVariable("POSTGRES_PASSWORD");

if (string.IsNullOrWhiteSpace(password))
{
    throw new InvalidOperationException(
        "POSTGRES_PASSWORD is missing from environment.");
}

var connectionBuilder =
    new NpgsqlConnectionStringBuilder(baseConnection)
    {
        Password = password
    };

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionBuilder.ConnectionString));

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<AssessmentRequestValidator>();
builder.Services.AddScoped<ApiKeyValidator>();
builder.Services.AddScoped<ReferenceDataService>();
builder.Services.AddScoped<RoutingService>();
builder.Services.AddScoped<AssessmentService>();
var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
