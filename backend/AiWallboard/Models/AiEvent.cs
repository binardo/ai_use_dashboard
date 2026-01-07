namespace AiWallboard.Models;

public class AiEvent
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string UserName { get; set; } = string.Empty;
    public string Department { get; set; } = "other";
    public string AppId { get; set; } = string.Empty;
    public string AppDisplayName { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int TokensIn { get; set; }
    public int TokensOut { get; set; }
    public int DurationMs { get; set; }
}

public class AppConfig
{
    public string AppId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public class DepartmentConfig
{
    public string DeptId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
}

public class AppStats
{
    public string AppId { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int CallsToday { get; set; }
}

public class UserStats
{
    public string UserDisplayName { get; set; } = string.Empty;
    public int CallsToday { get; set; }
    public int TokensInToday { get; set; }
    public int TokensOutToday { get; set; }
    public string Department { get; set; } = "other";
}

public class AggregatesResponse
{
    public int TotalCallsToday { get; set; }
    public List<AppStats> AppStats { get; set; } = new();
    public List<UserStats> TopUsers { get; set; } = new();
    public Dictionary<string, int> DepartmentCounts { get; set; } = new();
    public Dictionary<string, int> UniqueUsersPerDepartment { get; set; } = new();
    public string ConnectionStatus { get; set; } = "connected";
    public string DataMode { get; set; } = "Mock Data";
    public bool InitialDataLoaded { get; set; }
}

public class ConfigResponse
{
    public List<DepartmentConfig> Departments { get; set; } = new();
    public List<AppConfig> Apps { get; set; } = new();
}
