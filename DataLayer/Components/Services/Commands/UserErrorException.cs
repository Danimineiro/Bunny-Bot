namespace DataLayer.Components.Services.Commands;

public class UserErrorException(string message, string? remedy = null) : Exception(message)
{
    public string? Remedy { get; } = remedy;
}
