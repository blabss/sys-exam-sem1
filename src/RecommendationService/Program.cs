using RecommendationService.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton(new ProductStore(builder.Configuration["DatabasePath"]
    ?? Path.Combine(builder.Environment.ContentRootPath, "data", "recommendations.db")));

var app = builder.Build();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { service = "RecommendationService", status = "ok" }));

app.Run();
