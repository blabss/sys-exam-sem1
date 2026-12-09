using CheckoutService.Core;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddHttpClient("recommendations", client =>
    client.BaseAddress = new Uri(builder.Configuration["RecommendationUrl"] ?? "http://localhost:5102"));
builder.Services.AddSingleton<RecommendationClient>();
var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

app.MapControllers();
app.MapGet("/health", () => Results.Ok(new { service = "CheckoutService", status = "ok" }));
app.Run();
