using GamexBusinessPage.Services.Catalog;
using Microsoft.EntityFrameworkCore;

namespace GamexBusinessPage.Database;

/// <summary>
/// Brings the database up to date when the site starts: applies migrations and, the
/// first time, imports the catalogs from Data/*.json. The site is deployed over FTP,
/// so there is no other moment at which a command could be run.
/// </summary>
public static class DatabaseInitializer
{
    public static void Run(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<GamexDbContext>>();

        try
        {
            using var db = services.GetRequiredService<IDbContextFactory<GamexDbContext>>().CreateDbContext();
            db.Database.Migrate();
            ImportCatalogs(db, services.GetRequiredService<ICatalogStore>(), services.GetRequiredService<JsonCatalogStore>(), logger);
        }
        catch (Exception ex)
        {
            // The offer is still served from JSON (see CatalogCache), which beats a
            // site that does not start.
            logger.LogCritical(ex, "The database could not be prepared. Bookings will not work until it is reachable and the site restarts.");
        }
    }

    private static void ImportCatalogs(GamexDbContext db, ICatalogStore store, JsonCatalogStore json, ILogger logger)
    {
        Import("machines", () => db.Categories.Any(category => category.Kind == CatalogKind.Machines), () => store.SaveMachines(json.LoadMachines()));
        Import("services", () => db.Categories.Any(category => category.Kind == CatalogKind.Services), () => store.SaveServices(json.LoadServices()));
        Import("transport", () => db.Categories.Any(category => category.Kind == CatalogKind.Transport), () => store.SaveTransport(json.LoadTransport()));
        Import("manufacturers", () => db.Manufacturers.Any(), () => store.SaveManufacturers(json.LoadManufacturers()));

        // Each catalog on its own: one that cannot be imported does not stop the
        // others. SqlCatalogStore reads it from JSON until an import succeeds.
        void Import(string catalog, Func<bool> isImported, Action import)
        {
            try
            {
                if (!isImported())
                {
                    import();
                    logger.LogInformation("Imported {Catalog} from JSON.", catalog);
                }
            }
            catch (Exception ex)
            {
                logger.LogCritical(ex, "Importing {Catalog} from JSON failed. The site shows the JSON copy and tries again at the next start.", catalog);
            }
        }
    }
}
