namespace DataLayer.Model.ServiceModules;

public record ImageModule
{
    public List<ImageData> RandomImages { get; init; } = [];
}
