using DamageAssessmentApi.Data;
using DamageAssessmentApi.Models;
using DamageAssessmentApi.Services;
using DamageAssessmentApi.Validator;
using Microsoft.EntityFrameworkCore;
using DotNetEnv;

Env.TraversePath().Load();

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddScoped<ClaimHistoryService>();
builder.Services.AddScoped<WebhookOutboxService>();
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    var config = scope.ServiceProvider
        .GetRequiredService<IConfiguration>();

    if (!db.Corporations.Any(c => c.Id == 1))
    {
        var keyA = config["CORPORATION_A_API_KEY"];

        if (string.IsNullOrWhiteSpace(keyA))
        {
            throw new InvalidOperationException(
                "Corporation A API key is not configured.");
        }
        db.Corporations.Add(new Corporation
        {
            Id = 1,
            Name = "Insurance Company A",
            ApiKeyHash = ApiKeyGenerator.GenerateHash(keyA),
            IsActive = true
        });
    }

    if (!db.Corporations.Any(c => c.Id == 2))
    {
        var keyB = config["CORPORATION_B_API_KEY"];

        if (string.IsNullOrWhiteSpace(keyB))
        {
            throw new InvalidOperationException(
                "Corporation B API key is not configured.");
        }
        db.Corporations.Add(new Corporation
        {
            Id = 2,
            Name = "Insurance Company B",
            ApiKeyHash = ApiKeyGenerator.GenerateHash(keyB),
            IsActive = true,
            OverrideCountryCode = "DE",
            OverrideThreshold = 5000
        });
    }

    db.SaveChanges();
}
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthorization();

app.MapControllers();


app.Run();
