using System.Collections.Concurrent;
using AiWallboard.Models;

namespace AiWallboard.Services;

public class MockDataService
{
    private readonly UserDepartmentService _userDepartmentService;
    private readonly ConcurrentQueue<AiEvent> _recentEvents = new();
    private readonly ConcurrentDictionary<string, int> _userCallCounts = new();
    private readonly ConcurrentDictionary<string, int> _userTokensIn = new();
    private readonly ConcurrentDictionary<string, int> _userTokensOut = new();
    private readonly ConcurrentDictionary<string, int> _appCallCounts = new();
    private readonly ConcurrentDictionary<string, HashSet<string>> _departmentUsers = new();
    private readonly ConcurrentDictionary<string, int> _departmentCounts = new();
    private readonly Random _random = new();
    private int _totalCalls = 0;
    private bool _initialDataLoaded = false;
    private readonly object _lock = new();

    public static readonly List<AppConfig> Apps = new()
    {
        new() { AppId = "chatgpt", DisplayName = "ChatGPT", Color = "#2dd4bf" },
        new() { AppId = "sidekick", DisplayName = "Sidekick", Color = "#42a1ad" },
        new() { AppId = "cursor", DisplayName = "Cursor", Color = "#60a5fa" },
        new() { AppId = "vscode", DisplayName = "VS Code", Color = "#818cf8" },
        new() { AppId = "aiplayground", DisplayName = "AI Playground", Color = "#a78bfa" },
        new() { AppId = "perplexity", DisplayName = "Perplexity", Color = "#c084fc" }
    };

    public static readonly List<DepartmentConfig> Departments = new()
    {
        new() { DeptId = "operations", DisplayName = "Operations", Color = "#f97316" },
        new() { DeptId = "clients", DisplayName = "Clients", Color = "#3b82f6" },
        new() { DeptId = "investment", DisplayName = "Investment", Color = "#a855f7" },
        new() { DeptId = "other", DisplayName = "Other", Color = "#22c55e" }
    };

    private readonly string[] _models = new[]
    {
        "GPT-4", "GPT-4o", "GPT-3.5", "Claude-3", "Claude-3.5", "Gemini Pro", "Llama-3", "Mixtral"
    };

    public MockDataService(UserDepartmentService userDepartmentService)
    {
        _userDepartmentService = userDepartmentService;
        foreach (var dept in Departments)
        {
            _departmentUsers[dept.DeptId] = new HashSet<string>();
            _departmentCounts[dept.DeptId] = 0;
        }
        foreach (var app in Apps)
        {
            _appCallCounts[app.AppId] = 0;
        }
    }

    public async Task GenerateInitialDataAsync()
    {
        var users = _userDepartmentService.GetAllUsers();
        if (users.Count == 0)
        {
            users = new List<string> { "John Doe", "Jane Smith", "Bob Wilson", "Alice Brown" };
        }

        var initialEventCount = _random.Next(800, 1500);
        var baseTime = DateTime.UtcNow.Date;

        for (int i = 0; i < initialEventCount; i++)
        {
            var user = users[_random.Next(users.Count)];
            var app = Apps[_random.Next(Apps.Count)];
            var evt = CreateEvent(user, app, baseTime.AddMinutes(_random.Next(0, (int)(DateTime.UtcNow - baseTime).TotalMinutes)));
            RecordEvent(evt, addToRecent: false);
        }

        _initialDataLoaded = true;
        await Task.CompletedTask;
    }

    private AiEvent CreateEvent(string userName, AppConfig app, DateTime? timestamp = null)
    {
        var department = _userDepartmentService.GetDepartment(userName);
        return new AiEvent
        {
            Id = Guid.NewGuid().ToString(),
            Timestamp = timestamp ?? DateTime.UtcNow,
            UserName = userName,
            Department = department,
            AppId = app.AppId,
            AppDisplayName = app.DisplayName,
            Model = _models[_random.Next(_models.Length)],
            TokensIn = _random.Next(50, 2000),
            TokensOut = _random.Next(100, 4000),
            DurationMs = _random.Next(500, 8000)
        };
    }

    private void RecordEvent(AiEvent evt, bool addToRecent = true)
    {
        lock (_lock)
        {
            _totalCalls++;
            _userCallCounts.AddOrUpdate(evt.UserName, 1, (_, count) => count + 1);
            _userTokensIn.AddOrUpdate(evt.UserName, evt.TokensIn, (_, tokens) => tokens + evt.TokensIn);
            _userTokensOut.AddOrUpdate(evt.UserName, evt.TokensOut, (_, tokens) => tokens + evt.TokensOut);
            _appCallCounts.AddOrUpdate(evt.AppId, 1, (_, count) => count + 1);
            _departmentCounts.AddOrUpdate(evt.Department, 1, (_, count) => count + 1);

            if (!_departmentUsers.ContainsKey(evt.Department))
            {
                _departmentUsers[evt.Department] = new HashSet<string>();
            }
            _departmentUsers[evt.Department].Add(evt.UserName);

            if (addToRecent)
            {
                _recentEvents.Enqueue(evt);
                while (_recentEvents.Count > 50)
                {
                    _recentEvents.TryDequeue(out _);
                }
            }
        }
    }

    public AiEvent GenerateNewEvent()
    {
        var users = _userDepartmentService.GetAllUsers();
        if (users.Count == 0)
        {
            users = new List<string> { "John Doe", "Jane Smith", "Bob Wilson", "Alice Brown" };
        }

        var user = users[_random.Next(users.Count)];
        var app = Apps[_random.Next(Apps.Count)];
        var evt = CreateEvent(user, app);
        RecordEvent(evt);
        return evt;
    }

    public AggregatesResponse GetAggregates()
    {
        lock (_lock)
        {
            var topUsers = _userCallCounts
                .OrderByDescending(x => x.Value)
                .Take(10)
                .Select(x => new UserStats
                {
                    UserDisplayName = x.Key,
                    CallsToday = x.Value,
                    TokensInToday = _userTokensIn.GetValueOrDefault(x.Key, 0),
                    TokensOutToday = _userTokensOut.GetValueOrDefault(x.Key, 0),
                    Department = _userDepartmentService.GetDepartment(x.Key)
                })
                .ToList();

            var appStats = Apps.Select(app => new AppStats
            {
                AppId = app.AppId,
                DisplayName = app.DisplayName,
                Color = app.Color,
                CallsToday = _appCallCounts.GetValueOrDefault(app.AppId, 0)
            })
            .OrderByDescending(x => x.CallsToday)
            .ToList();

            var departmentCounts = Departments.ToDictionary(
                d => d.DeptId,
                d => _departmentCounts.GetValueOrDefault(d.DeptId, 0)
            );

            var uniqueUsersPerDepartment = Departments.ToDictionary(
                d => d.DeptId,
                d => _departmentUsers.GetValueOrDefault(d.DeptId, new HashSet<string>()).Count
            );

            return new AggregatesResponse
            {
                TotalCallsToday = _totalCalls,
                AppStats = appStats,
                TopUsers = topUsers,
                DepartmentCounts = departmentCounts,
                UniqueUsersPerDepartment = uniqueUsersPerDepartment,
                ConnectionStatus = "mock",
                DataMode = "Mock Data",
                InitialDataLoaded = _initialDataLoaded
            };
        }
    }

    public List<AiEvent> GetRecentEvents()
    {
        return _recentEvents.ToList().OrderByDescending(e => e.Timestamp).ToList();
    }

    public bool IsInitialDataLoaded => _initialDataLoaded;
}
