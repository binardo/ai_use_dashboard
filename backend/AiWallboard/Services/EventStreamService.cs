using System.Collections.Concurrent;
using AiWallboard.Models;

namespace AiWallboard.Services;

public class EventStreamService
{
    private readonly ConcurrentDictionary<string, StreamWriter> _clients = new();
    private readonly ILogger<EventStreamService> _logger;

    public EventStreamService(ILogger<EventStreamService> logger)
    {
        _logger = logger;
    }

    public string AddClient(StreamWriter writer)
    {
        var clientId = Guid.NewGuid().ToString();
        _clients[clientId] = writer;
        _logger.LogInformation("Client {ClientId} connected. Total clients: {Count}", clientId, _clients.Count);
        return clientId;
    }

    public void RemoveClient(string clientId)
    {
        _clients.TryRemove(clientId, out _);
        _logger.LogInformation("Client {ClientId} disconnected. Total clients: {Count}", clientId, _clients.Count);
    }

    public async Task BroadcastEventAsync(AiEvent evt)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(evt, new System.Text.Json.JsonSerializerOptions
        {
            PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
        });

        var deadClients = new List<string>();

        foreach (var (clientId, writer) in _clients)
        {
            try
            {
                await writer.WriteLineAsync($"data: {json}");
                await writer.WriteLineAsync();
                await writer.FlushAsync();
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send event to client {ClientId}", clientId);
                deadClients.Add(clientId);
            }
        }

        foreach (var clientId in deadClients)
        {
            RemoveClient(clientId);
        }
    }

    public int ClientCount => _clients.Count;
}
