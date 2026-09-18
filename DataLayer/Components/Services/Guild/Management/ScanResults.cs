namespace DataLayer.Components.Services.Guild.Management;

public class ScanResults
{
    public List<string> ErrorMessages { get; } = [];
    public List<string> WarningMessages { get; } = [];
    public List<string> SuccessMessages { get; } = [];
    public List<string> InfoMessages { get; } = [];
}
