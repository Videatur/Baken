using Azure.Core;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Queues;
using Baken.Contracts;
using Baken.Infrastructure.Auditing;
using Baken.Infrastructure.Messaging;
using Baken.Infrastructure.Persistence;
using Baken.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Baken.Infrastructure;

public static class InfrastructureExtensions
{
    public static IHostApplicationBuilder AddInfrastructure(this IHostApplicationBuilder builder)
    {
        AddDatabase(builder);
        AddStorage(builder);

        builder.Services.AddHostedService<OutboxDispatcher>();
        return builder;
    }

    /// <summary>
    /// Creates the database, containers and queue. Meant for a laptop and for tests:
    /// in Azure the pipeline runs the migrations and Bicep creates the storage.
    /// </summary>
    public static async Task PrepareLocalEnvironmentAsync(this IHost app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var services = scope.ServiceProvider;

        await services.GetRequiredService<BakenDbContext>().Database.MigrateAsync();
        var blobs = services.GetRequiredService<BlobServiceClient>();
        await blobs.GetBlobContainerClient(EvidenceStore.ContainerName).CreateIfNotExistsAsync();
        await blobs.GetBlobContainerClient(DigestStore.ContainerName).CreateIfNotExistsAsync();
        await services.GetRequiredService<QueueServiceClient>().GetQueueClient(Queues.IncidentDeadlines).CreateIfNotExistsAsync();
    }

    private static void AddDatabase(IHostApplicationBuilder builder)
    {
        var connectionString = builder.Configuration.GetConnectionString("Baken")
            ?? throw new InvalidOperationException("Connection string 'Baken' is missing.");

        builder.Services.AddScoped<TenantSessionInterceptor>();
        builder.Services.AddScoped<AuditInterceptor>();
        builder.Services.AddScoped<OutboxInterceptor>();
        builder.Services.AddDbContext<BakenDbContext>((services, options) => options
            .UseSqlServer(connectionString, sql => sql
                // One statement per row. EF Core inserts four or more audit entries with a MERGE, to read back their
                // numbers, and SQL Server refuses MERGE on an append-only table. Saves are small, so this costs little.
                .MaxBatchSize(1)
                .EnableRetryOnFailure()
                .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery))
            .AddInterceptors(
                services.GetRequiredService<TenantSessionInterceptor>(),
                services.GetRequiredService<AuditInterceptor>(),
                services.GetRequiredService<OutboxInterceptor>()));

        builder.Services.AddScoped<IncidentNumbering>();
        builder.Services.AddScoped<AuditLedger>();
        builder.Services.AddHealthChecks().AddDbContextCheck<BakenDbContext>();
    }

    /// <summary>Locally a connection string points to Azurite. In Azure only the account name is set and the managed identity signs in.</summary>
    private static void AddStorage(IHostApplicationBuilder builder)
    {
        var queueOptions = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };

        if (builder.Configuration.GetConnectionString("Storage") is { Length: > 0 } connectionString)
        {
            builder.Services.AddSingleton(new BlobServiceClient(connectionString));
            builder.Services.AddSingleton(new QueueServiceClient(connectionString, queueOptions));
        }
        else
        {
            var account = builder.Configuration["Storage:AccountName"]
                ?? throw new InvalidOperationException("Set ConnectionStrings:Storage or Storage:AccountName.");
            TokenCredential credential = new DefaultAzureCredential();

            builder.Services.AddSingleton(new BlobServiceClient(new Uri($"https://{account}.blob.core.windows.net"), credential));
            builder.Services.AddSingleton(new QueueServiceClient(new Uri($"https://{account}.queue.core.windows.net"), credential, queueOptions));
        }

        builder.Services.AddSingleton<EvidenceStore>();
        builder.Services.AddSingleton<DigestStore>();
    }
}
