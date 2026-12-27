using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Baken.Infrastructure.Persistence;

/// <summary>
/// Tells SQL Server which tenant a connection works for. The row-level security policy compares it with
/// the TenantId of every row, so even raw SQL can't read or write another company's data.
/// </summary>
public sealed class TenantSessionInterceptor(ICurrentUser user) : DbConnectionInterceptor
{
    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        if (user.TenantId is { } tenantId)
        {
            using var command = CreateCommand(connection, tenantId);
            command.ExecuteNonQuery();
        }
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection, ConnectionEndEventData eventData, CancellationToken cancellationToken = default)
    {
        if (user.TenantId is { } tenantId)
        {
            await using var command = CreateCommand(connection, tenantId);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    /// <summary>
    /// The value is read-only for as long as the connection is in use: injected SQL can't switch to another tenant.
    /// The connection pool clears it before handing the connection to the next request.
    /// </summary>
    private static DbCommand CreateCommand(DbConnection connection, Guid tenantId)
    {
        var command = connection.CreateCommand();
        command.CommandText = "EXEC sp_set_session_context @key = N'TenantId', @value = @tenantId, @read_only = 1";

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@tenantId";
        parameter.Value = tenantId;
        command.Parameters.Add(parameter);
        return command;
    }
}
