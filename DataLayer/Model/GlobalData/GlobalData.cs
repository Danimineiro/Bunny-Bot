using DataLayer.Model.GlobalData.GlobalUsers;

namespace DataLayer.Model.GlobalData;

public sealed class GlobalData
{
    public UserDatas UserDatas { get; init; } = new();
}
