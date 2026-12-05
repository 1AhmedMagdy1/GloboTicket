using System;
using System.Collections.Generic;
using System.Text;
using GloboTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
namespace GloboTicket.Infrastructure.Persistence.Interceptors
{
    public class AuditableSaveChangesInterceptor(TimeProvider timeProvider):SaveChangesInterceptor
    {

        public  override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            
           
            if(!result.HasResult)
            UpdateEntities(eventData.Context);

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            if(!result.HasResult)
            {
                UpdateEntities(eventData.Context);
            }
            return base.SavingChanges(eventData, result);
        }

        private void UpdateEntities(DbContext? context)
        {
            if(context == null) return;

            if (context.ChangeTracker.AutoDetectChangesEnabled == false)
                context.ChangeTracker.DetectChanges();

            var entries = context.ChangeTracker
                .Entries<AuditableEntity>()
                .Where(e=>e.State==EntityState.Added || e.State == EntityState.Modified);
            
            var Time= timeProvider.GetUtcNow();
            foreach (var entry in entries)
            {
                if (entry.State == EntityState.Added)
                
                    entry.Entity.CreatedAt = Time;
                 

                
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = Time;
                    entry.Property(x => x.CreatedAt).IsModified = false;
                }
            }
        }
    
    
    
    }
}
