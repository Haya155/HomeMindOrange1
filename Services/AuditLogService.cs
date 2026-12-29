using System.Globalization;
using System.Security.Claims;
using System.Text.Json;
using HomeMindOrange1.Data;
using HomeMindOrange1.Models;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HomeMindOrange1.Services;

public sealed class AuditLogService(ApplicationDbContext db, IServiceScopeFactory scopes, ILogger<AuditLogService> logger)
{
    // Pass only explicitly selected, non-secret values, never whole entities or request bodies.
    // Stage participates in the caller's SaveChanges/transaction.
    public void Stage(ClaimsPrincipal actor, string action, string entityType, object entityId,
        string description, object? oldValues = null, object? newValues = null, bool success = true)
        => db.AuditLogs.Add(Create(actor, action, entityType, entityId, description, oldValues, newValues, success));

    // Identity operations commit independently. Use a separately scoped context to avoid
    // saving tracked Identity entities accidentally after a failed UserManager call.
    public async Task RecordOutcomeAsync(ClaimsPrincipal actor, string action, string entityType, object entityId,
        string description, object? oldValues = null, object? newValues = null, bool success = true)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var isolated = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            isolated.AuditLogs.Add(Create(actor, action, entityType, entityId, description, oldValues, newValues, success));
            await isolated.SaveChangesAsync();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Could not persist audit outcome for {Action} on {EntityType}.", action, entityType);
        }
    }

    private static AuditLog Create(ClaimsPrincipal actor, string action, string entityType, object entityId,
        string description, object? oldValues, object? newValues, bool success)
        => new()
        {
            UserId = actor.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("An authenticated actor ID is required."),
            Action = action,
            EntityType = entityType,
            EntityId = Convert.ToString(entityId, CultureInfo.InvariantCulture) ?? "",
            Description = description,
            OldValues = oldValues == null ? null : JsonSerializer.Serialize(oldValues),
            NewValues = newValues == null ? null : JsonSerializer.Serialize(newValues),
            CreatedAt = DateTime.UtcNow,
            IsSuccessful = success
        };
}
