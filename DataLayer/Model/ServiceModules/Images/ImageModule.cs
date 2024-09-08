namespace DataLayer.Model.ServiceModules.Images;

public record ImageModule
{
    public List<ImageData> RandomImages { get; init; } = [];
}
