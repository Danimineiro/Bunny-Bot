namespace DataLayer.Model.GlobalData.GlobalUsers;

[Flags]
public enum ServicePresence : ulong
{
    None = 1 << 0,
    ImageModule = 1 << 1,
    BirthdayModule = 1 << 2,
    ReactionModule = 1 << 3
}
