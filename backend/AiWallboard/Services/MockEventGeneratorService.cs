namespace AiWallboard.Services;

public class MockEventGeneratorService : BackgroundService
{
    private readonly MockDataService _mockDataService;
    private readonly EventStreamService _eventStreamService;
    private readonly ILogger<MockEventGeneratorService> _logger;
    private readonly Random _random = new();

    public MockEventGeneratorService(
        MockDataService mockDataService,
        EventStreamService eventStreamService,
        ILogger<MockEventGeneratorService> logger)
    {
        _mockDataService = mockDataService;
        _eventStreamService = eventStreamService;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Mock event generator starting...");
        
        await _mockDataService.GenerateInitialDataAsync();
        _logger.LogInformation("Initial mock data generated");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var delayMs = _random.Next(1500, 5000);
                await Task.Delay(delayMs, stoppingToken);

                var evt = _mockDataService.GenerateNewEvent();
                await _eventStreamService.BroadcastEventAsync(evt);
                
                _logger.LogDebug("Generated event for user {User} using {App}", evt.UserName, evt.AppDisplayName);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating mock event");
                await Task.Delay(1000, stoppingToken);
            }
        }

        _logger.LogInformation("Mock event generator stopped");
    }
}
