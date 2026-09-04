namespace DataLayer.Components;

public class CommandHandlerException(string message) : Exception(message);

public class UserErrorException(string message, string? remedy = null) : Exception(message)
{
    public string? Remedy { get; } = remedy;
}
