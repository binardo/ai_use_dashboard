using AiWallboard.Models;
using AiWallboard.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

builder.Services.AddSingleton<UserDepartmentService>();
builder.Services.AddSingleton<MockDataService>();
builder.Services.AddSingleton<EventStreamService>();
builder.Services.AddHostedService<MockEventGeneratorService>();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors();

app.MapGet("/api/config", () =>
{
    return new ConfigResponse
    {
        Departments = MockDataService.Departments,
        Apps = MockDataService.Apps
    };
})
.WithName("GetConfig")
.WithOpenApi();

app.MapGet("/api/aggregates", (MockDataService mockDataService) =>
{
    return mockDataService.GetAggregates();
})
.WithName("GetAggregates")
.WithOpenApi();

app.MapGet("/api/events/recent", (MockDataService mockDataService) =>
{
    return mockDataService.GetRecentEvents();
})
.WithName("GetRecentEvents")
.WithOpenApi();

app.MapGet("/api/events/stream", async (HttpContext context, EventStreamService eventStreamService) =>
{
    context.Response.Headers.Append("Content-Type", "text/event-stream");
    context.Response.Headers.Append("Cache-Control", "no-cache");
    context.Response.Headers.Append("Connection", "keep-alive");

    var writer = new StreamWriter(context.Response.Body);
    var clientId = eventStreamService.AddClient(writer);

    try
    {
        await writer.WriteLineAsync(": connected");
        await writer.WriteLineAsync();
        await writer.FlushAsync();

        var cancellationToken = context.RequestAborted;
        while (!cancellationToken.IsCancellationRequested)
        {
            await Task.Delay(30000, cancellationToken);
            await writer.WriteLineAsync(": keepalive");
            await writer.WriteLineAsync();
            await writer.FlushAsync();
        }
    }
    catch (OperationCanceledException)
    {
    }
    finally
    {
        eventStreamService.RemoveClient(clientId);
    }
})
.WithName("EventStream")
.WithOpenApi();

app.MapGet("/health", () => Results.Ok(new { status = "healthy" }))
.WithName("Health")
.WithOpenApi();

app.Run();
