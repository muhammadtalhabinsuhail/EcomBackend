// =============================================================================
//  Services/BaseEntityService.cs
//  NEW FILE — Inheritance pillar: generic base every admin entity-service can
//  derive from. Holds the shared, protected (Encapsulation) DbContext field
//  and a virtual Query() hook that subclasses override to attach their own
//  .Include(...) chains (Polymorphism — runtime override, not overload).
// =============================================================================
using System.Linq;
using EcomBackend.Models;

namespace EcomBackend.Services
{
    public abstract class BaseEntityService<TEntity> where TEntity : class
    {
        // protected, not public -> Encapsulation: subclasses can use it,
        // outside code (controllers) never gets a direct handle on the DbContext.
        protected readonly AppDbContext Context;

        protected BaseEntityService(AppDbContext context)
        {
            Context = context;
        }

        // virtual = safe default (no includes). Subclasses override to
        // customize eager-loading per entity. This is the Polymorphism hook.
        protected virtual IQueryable<TEntity> Query() => Context.Set<TEntity>().AsQueryable();
    }
}