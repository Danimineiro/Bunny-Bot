namespace DataLayer.Model;

public readonly record struct LaunchVars
{
    public required string Token { get; init; }
    public required string ApplicationName { get; init; }
    public required ulong ManagementServer { get; init; }
}
