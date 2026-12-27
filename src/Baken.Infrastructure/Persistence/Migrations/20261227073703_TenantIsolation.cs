using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Baken.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Row-level security: every table with a TenantId only shows and accepts rows of the tenant in the session
    /// context, which <see cref="TenantSessionInterceptor"/> sets. Without a tenant, nothing is visible.
    /// A new table with tenant data has to be added to the policy in its own migration; a test checks that.
    /// </summary>
    public partial class TenantIsolation : Migration
    {
        private static readonly string[] Tables =
        [
            "Assessments", "AuditTrail", "ControlAnswers", "EvidenceFiles", "ImprovementActions", "IncidentCounters",
            "IncidentNotes", "IncidentReports", "Incidents", "Organisations", "SentReminders", "SupplierQuestionnaires", "Suppliers",
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA security;");
            migrationBuilder.Sql("""
                CREATE FUNCTION security.IsCurrentTenant(@TenantId uniqueidentifier)
                RETURNS TABLE
                WITH SCHEMABINDING
                AS RETURN
                    SELECT 1 AS IsAllowed
                    WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier);
                """);

            // The filter hides rows of other tenants from reads, updates and deletes; the block refuses to write them.
            var predicates = Tables.SelectMany(table => new[]
            {
                $"ADD FILTER PREDICATE security.IsCurrentTenant(TenantId) ON dbo.{table}",
                $"ADD BLOCK PREDICATE security.IsCurrentTenant(TenantId) ON dbo.{table}",
            });
            migrationBuilder.Sql($"CREATE SECURITY POLICY security.TenantPolicy {string.Join(", ", predicates)} WITH (STATE = ON);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP SECURITY POLICY security.TenantPolicy;");
            migrationBuilder.Sql("DROP FUNCTION security.IsCurrentTenant;");
            migrationBuilder.Sql("DROP SCHEMA security;");
        }
    }
}
