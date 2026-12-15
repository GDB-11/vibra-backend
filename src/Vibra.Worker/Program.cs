using Npgsql;
using Vibra.Modules.Catalog.Api;
using Vibra.Modules.Streaming.Api;
using Vibra.Worker;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSingleton(TimeProvider.System);

// La sesión de la base de datos va siempre en UTC (decisión 017). Las migraciones las aplica la API.
builder.Services.AddSingleton(services => NpgsqlDataSource.Create(
    new NpgsqlConnectionStringBuilder(
        services.GetRequiredService<IConfiguration>().GetConnectionString("Postgres")
        ?? throw new InvalidOperationException("Falta la configuración ConnectionStrings:Postgres."))
    {
        Timezone = "UTC",
    }.ConnectionString));

builder.Services
    .AddStreamingIngestWorker()
    .AddCatalogTrackPublishing();

builder.Services.AddHostedService<IngestWorker>();

builder.Build().Run();
