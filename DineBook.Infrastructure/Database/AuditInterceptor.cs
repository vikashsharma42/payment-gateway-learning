using DineBook.Domain.Abstractions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace DineBook.Infrastructure.Database
{
    public class AuditInterceptor : SaveChangesInterceptor
    {
        private readonly ICurrentUserProvider _currentUserProvider;

        public AuditInterceptor(ICurrentUserProvider currentUserProvider)
        {
            _currentUserProvider = currentUserProvider;
        }

        public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
        {
            var username = _currentUserProvider?.UserName ?? "Anonymous";

            foreach (var entry in eventData.Context.ChangeTracker.Entries())
            {
                if (entry.Entity is IAuditableEntity auditableEntity)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            auditableEntity.CreatedBy = username;
                            auditableEntity.CreatedDateTime = DateTimeOffset.UtcNow;
                            auditableEntity.UpdatedBy = username;
                            auditableEntity.UpdatedDateTime = DateTimeOffset.UtcNow;
                            break;

                        case EntityState.Modified:
                            auditableEntity.UpdatedBy = username;
                            auditableEntity.UpdatedDateTime = DateTimeOffset.UtcNow;
                            break;

                        case EntityState.Detached:
                            break;
                        case EntityState.Unchanged:
                            break;
                        case EntityState.Deleted:
                            break;
                        default:
                            break;
                    }
                }
            }

            return base.SavingChanges(eventData, result);
        }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var username = _currentUserProvider?.UserName ?? "Anonymous";

            foreach (var entry in eventData.Context.ChangeTracker.Entries())
            {
                if (entry.Entity is IAuditableEntity auditableEntity)
                {
                    switch (entry.State)
                    {
                        case EntityState.Added:
                            auditableEntity.CreatedBy = username;
                            auditableEntity.CreatedDateTime = DateTimeOffset.UtcNow;
                            auditableEntity.UpdatedBy = username;
                            auditableEntity.UpdatedDateTime = DateTimeOffset.UtcNow;
                            break;

                        case EntityState.Modified:
                            auditableEntity.UpdatedBy = username;
                            auditableEntity.UpdatedDateTime = DateTimeOffset.UtcNow;
                            break;

                        case EntityState.Detached:
                            break;
                        case EntityState.Unchanged:
                            break;
                        case EntityState.Deleted:
                            break;
                        default:
                            break;
                    }
                }
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }
}
