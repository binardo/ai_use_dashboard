namespace AiWallboard.Services;

public class UserDepartmentService
{
    private readonly Dictionary<string, string> _userDepartments = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _validDepartments = new() { "operations", "clients", "investment", "other" };

    public UserDepartmentService()
    {
        LoadUserDepartments();
    }

    private void LoadUserDepartments()
    {
        var csvPath = Path.Combine(AppContext.BaseDirectory, "Data", "UserDepartments.csv");
        if (!File.Exists(csvPath))
        {
            Console.WriteLine($"Warning: UserDepartments.csv not found at {csvPath}");
            return;
        }

        var lines = File.ReadAllLines(csvPath);
        foreach (var line in lines.Skip(1))
        {
            var parts = line.Split(',');
            if (parts.Length >= 4)
            {
                var fullName = parts[0].Trim();
                var department = NormalizeDepartment(parts[3].Trim());
                _userDepartments[fullName] = department;
            }
        }
        Console.WriteLine($"Loaded {_userDepartments.Count} user-department mappings");
    }

    private string NormalizeDepartment(string department)
    {
        var lower = department.ToLowerInvariant();
        return lower switch
        {
            "operations" => "operations",
            "clients" => "clients",
            "investment" => "investment",
            "technology" or "hr" or "finance" or "other" => "other",
            _ => "other"
        };
    }

    public string GetDepartment(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
            return "other";

        if (_userDepartments.TryGetValue(userName, out var department))
            return department;

        return "other";
    }

    public List<string> GetAllUsers()
    {
        return _userDepartments.Keys.ToList();
    }
}
