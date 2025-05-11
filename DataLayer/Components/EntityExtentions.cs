using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace DataLayer.Components;
public static class EntityExtentions
{
    public static void Reset(this EntityEntry entity)
    {
        switch (entity.State)
        {
            case EntityState.Modified:
            case EntityState.Deleted:
                entity.State = EntityState.Modified; //Revert changes made to deleted entity.
                entity.State = EntityState.Unchanged;
                break;

            case EntityState.Added:
                entity.State = EntityState.Detached;
                break;
        }
    }
}
