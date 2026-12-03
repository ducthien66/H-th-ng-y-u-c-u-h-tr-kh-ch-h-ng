using System.Text.Json.Serialization;
using Support.Api.Services;
using Support.Infrastructure;
using Support.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
});

builder.Services.AddSupportPersistence(builder.Configuration);
builder.Services.AddSupportMessaging(builder.Configuration);
builder.Services.AddScoped<ITicketService, TicketService>();

var app = builder.Build();

await SupportDbInitializer.InitializeAsync(app.Services);

app.UseExceptionHandler();
app.UseCors();
app.UseDefaultFiles();
app.UseStaticFiles();

app.MapOpenApi();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Customer Support API v1");
});

app.MapGet("/health", () => Results.Ok(new { status = "Healthy", service = "Support.Api" }));
app.MapControllers();

app.Run();

namespace Support.Api
{
    public sealed class SupportApiEntryPoint;
}
