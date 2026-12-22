using GamexBusinessPage.Database;
using GamexBusinessPage.Models.Catalog;
using Microsoft.EntityFrameworkCore;

namespace GamexBusinessPage.Services.Catalog;

/// <summary>
/// The catalogs in SQL Server. One that is empty there has not been imported yet
/// (see DatabaseInitializer) and is read from JSON, for the public pages and the
/// panel alike: a save in the panel then stores the whole of it, not just one item.
/// </summary>
public sealed class SqlCatalogStore : ICatalogStore
{
    private readonly IDbContextFactory<GamexDbContext> _contextFactory;
    private readonly JsonCatalogStore _json;

    public SqlCatalogStore(IDbContextFactory<GamexDbContext> contextFactory, JsonCatalogStore json)
    {
        _contextFactory = contextFactory;
        _json = json;
    }

    public Dictionary<string, List<MachineItem>> LoadMachines()
    {
        using var db = _contextFactory.CreateDbContext();
        var rows = WithDetails(db.Machines)
            .AsNoTracking()
            .Where(machine => !machine.IsArchived)
            .OrderBy(machine => machine.SortOrder)
            .ThenBy(machine => machine.Id)
            .ToList();

        var data = Group(db, CatalogKind.Machines, rows, row => row.CategoryId, row => new MachineItem
        {
            Id = row.Id,
            Brand = row.Brand,
            Model = row.Model,
            Type = row.Type,
            ProductionYear = row.ProductionYear,
            Weight = row.Weight,
            Description = row.Description,
            RentalOptions = row.RentalOptions,
            Notes = row.Notes,
            Images = ToImages(row.Images),
            Equipment = row.Equipment.OrderBy(item => item.SortOrder).Select(item => item.Name).ToList(),
            Specifications = row.Specifications.OrderBy(item => item.SortOrder).ToDictionary(item => item.Name, item => item.Value)
        });
        return data.Count > 0 ? data : _json.LoadMachines();
    }

    public Dictionary<string, List<ServiceItem>> LoadServices()
    {
        using var db = _contextFactory.CreateDbContext();
        var rows = db.Services.AsNoTracking().Include(row => row.Images).OrderBy(row => row.SortOrder).ThenBy(row => row.Id).ToList();

        var data = Group(db, CatalogKind.Services, rows, row => row.CategoryId, row => new ServiceItem
        {
            Id = row.Id,
            Name = row.Name,
            Description = row.Description,
            Highlight = row.Highlight,
            PageHeading = row.PageHeading,
            PageText = row.PageText,
            MetaDescription = row.MetaDescription,
            Images = ToImages(row.Images)
        });
        return data.Count > 0 ? data : _json.LoadServices();
    }

    public Dictionary<string, List<TransportItem>> LoadTransport()
    {
        using var db = _contextFactory.CreateDbContext();
        var rows = db.Transport.AsNoTracking().Include(row => row.Images).OrderBy(row => row.SortOrder).ThenBy(row => row.Id).ToList();

        var data = Group(db, CatalogKind.Transport, rows, row => row.CategoryId, row => new TransportItem
        {
            Id = row.Id,
            Vehicle = row.Vehicle,
            Description = row.Description,
            WeightLimit = row.WeightLimit,
            Highlight = row.Highlight,
            PageHeading = row.PageHeading,
            PageText = row.PageText,
            MetaDescription = row.MetaDescription,
            Images = ToImages(row.Images)
        });
        return data.Count > 0 ? data : _json.LoadTransport();
    }

    public List<Manufacturer> LoadManufacturers()
    {
        using var db = _contextFactory.CreateDbContext();
        var manufacturers = db.Manufacturers
            .AsNoTracking()
            .OrderBy(row => row.SortOrder)
            .ThenBy(row => row.Id)
            .Select(row => new Manufacturer
            {
                Name = row.Name,
                Logo = row.Logo,
                LogoWidth = row.LogoWidth,
                LogoHeight = row.LogoHeight
            })
            .ToList();
        return manufacturers.Count > 0 ? manufacturers : _json.LoadManufacturers();
    }

    public void SaveMachines(Dictionary<string, List<MachineItem>> data)
    {
        using var db = _contextFactory.CreateDbContext();
        var categories = SyncCategories(db, CatalogKind.Machines, data.Keys);
        var existing = WithDetails(db.Machines).Where(machine => !machine.IsArchived).ToDictionary(machine => machine.Id);
        var sortOrder = 0;

        foreach (var (categoryName, items) in data)
        {
            foreach (var item in items)
            {
                // Rows are matched by id, so a machine that was renamed or moved to
                // another category stays the same row and keeps its bookings.
                if (!existing.Remove(item.Id, out var row))
                {
                    row = new MachineEntity();
                    db.Machines.Add(row);
                }

                row.Category = categories[categoryName];
                row.Slug = item.Slug;
                row.Brand = item.Brand;
                row.Model = item.Model;
                row.Type = item.Type;
                row.ProductionYear = item.ProductionYear;
                row.Weight = item.Weight;
                row.Description = item.Description;
                row.RentalOptions = item.RentalOptions;
                row.Notes = item.Notes;
                row.SortOrder = sortOrder++;
                SyncImages(row.Images, item.Images);
                SyncEquipment(row.Equipment, item.Equipment);
                SyncSpecifications(row.Specifications, item.Specifications);
            }
        }

        // Whatever is left was removed in the admin panel.
        var removedIds = existing.Keys.ToList();
        var bookedIds = db.Bookings
            .Where(booking => removedIds.Contains(booking.MachineId))
            .Select(booking => booking.MachineId)
            .Distinct()
            .ToHashSet();

        foreach (var row in existing.Values)
        {
            if (bookedIds.Contains(row.Id))
            {
                row.IsArchived = true;
                row.CategoryId = null;
            }
            else
            {
                db.Machines.Remove(row);
            }
        }

        db.SaveChanges();
    }

    public void SaveServices(Dictionary<string, List<ServiceItem>> data)
    {
        using var db = _contextFactory.CreateDbContext();
        var categories = SyncCategories(db, CatalogKind.Services, data.Keys);
        var existing = db.Services.Include(service => service.Images).ToDictionary(service => service.Id);
        var sortOrder = 0;

        foreach (var (categoryName, items) in data)
        {
            foreach (var item in items)
            {
                if (!existing.Remove(item.Id, out var row))
                {
                    row = new ServiceEntity();
                    db.Services.Add(row);
                }

                row.Category = categories[categoryName];
                row.Name = item.Name;
                row.Description = item.Description;
                row.Highlight = item.Highlight;
                row.PageHeading = item.PageHeading;
                row.PageText = item.PageText;
                row.MetaDescription = item.MetaDescription;
                row.SortOrder = sortOrder++;
                SyncImages(row.Images, item.Images);
            }
        }

        db.Services.RemoveRange(existing.Values);
        db.SaveChanges();
    }

    public void SaveTransport(Dictionary<string, List<TransportItem>> data)
    {
        using var db = _contextFactory.CreateDbContext();
        var categories = SyncCategories(db, CatalogKind.Transport, data.Keys);
        var existing = db.Transport.Include(transport => transport.Images).ToDictionary(transport => transport.Id);
        var sortOrder = 0;

        foreach (var (categoryName, items) in data)
        {
            foreach (var item in items)
            {
                if (!existing.Remove(item.Id, out var row))
                {
                    row = new TransportEntity();
                    db.Transport.Add(row);
                }

                row.Category = categories[categoryName];
                row.Vehicle = item.Vehicle;
                row.Description = item.Description;
                row.WeightLimit = item.WeightLimit;
                row.Highlight = item.Highlight;
                row.PageHeading = item.PageHeading;
                row.PageText = item.PageText;
                row.MetaDescription = item.MetaDescription;
                row.SortOrder = sortOrder++;
                SyncImages(row.Images, item.Images);
            }
        }

        db.Transport.RemoveRange(existing.Values);
        db.SaveChanges();
    }

    public void SaveManufacturers(List<Manufacturer> manufacturers)
    {
        using var db = _contextFactory.CreateDbContext();

        // A short list nothing else refers to, so it is simply written anew.
        db.Manufacturers.RemoveRange(db.Manufacturers);
        db.Manufacturers.AddRange(manufacturers.Select((manufacturer, index) => new ManufacturerEntity
        {
            Name = manufacturer.Name,
            Logo = manufacturer.Logo,
            LogoWidth = manufacturer.LogoWidth,
            LogoHeight = manufacturer.LogoHeight,
            SortOrder = index
        }));
        db.SaveChanges();
    }

    /// <summary>
    /// Builds the dictionary the pages expect: categories in display order, the
    /// empty ones included, since the admin panel keeps those too.
    /// </summary>
    private static Dictionary<string, List<TItem>> Group<TRow, TItem>(
        GamexDbContext db,
        CatalogKind kind,
        List<TRow> rows,
        Func<TRow, int?> categoryId,
        Func<TRow, TItem> map)
    {
        var byCategory = rows.ToLookup(categoryId);
        var result = new Dictionary<string, List<TItem>>(StringComparer.OrdinalIgnoreCase);
        var categories = db.Categories
            .AsNoTracking()
            .Where(category => category.Kind == kind)
            .OrderBy(category => category.SortOrder)
            .ThenBy(category => category.Id);

        foreach (var category in categories)
        {
            result[category.Name] = byCategory[category.Id].Select(map).ToList();
        }

        return result;
    }

    private static Dictionary<string, CategoryEntity> SyncCategories(GamexDbContext db, CatalogKind kind, IEnumerable<string> names)
    {
        var existing = db.Categories
            .Where(category => category.Kind == kind)
            .ToDictionary(category => category.Name, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, CategoryEntity>(StringComparer.OrdinalIgnoreCase);

        foreach (var name in names)
        {
            if (!existing.Remove(name, out var row))
            {
                row = new CategoryEntity { Kind = kind };
                db.Categories.Add(row);
            }

            row.Name = name;
            row.SortOrder = result.Count;
            result[name] = row;
        }

        db.Categories.RemoveRange(existing.Values);
        return result;
    }

    private static IQueryable<MachineEntity> WithDetails(IQueryable<MachineEntity> machines)
    {
        return machines
            .Include(machine => machine.Images)
            .Include(machine => machine.Equipment)
            .Include(machine => machine.Specifications)
            .AsSplitQuery();
    }

    private static List<CatalogImage> ToImages(IEnumerable<ImageEntity> images)
    {
        return images
            .OrderBy(image => image.SortOrder)
            .Select(image => new CatalogImage { Path = image.Path, IsMain = image.IsMain })
            .ToList();
    }

    // The Sync* methods below rewrite child rows only when they differ, so saving
    // one machine does not touch the rows of all the others.

    private static void SyncImages<TImage>(List<TImage> rows, List<CatalogImage>? images)
        where TImage : ImageEntity, new()
    {
        var wanted = (images ?? []).Where(image => !string.IsNullOrWhiteSpace(image.Path)).ToList();
        if (rows.OrderBy(row => row.SortOrder).Select(row => (row.Path, row.IsMain))
            .SequenceEqual(wanted.Select(image => (image.Path!, image.IsMain))))
        {
            return;
        }

        rows.Clear();
        rows.AddRange(wanted.Select((image, index) => new TImage { Path = image.Path!, IsMain = image.IsMain, SortOrder = index }));
    }

    private static void SyncEquipment(List<EquipmentEntity> rows, List<string>? equipment)
    {
        var wanted = equipment ?? [];
        if (rows.OrderBy(row => row.SortOrder).Select(row => row.Name).SequenceEqual(wanted))
        {
            return;
        }

        rows.Clear();
        rows.AddRange(wanted.Select((name, index) => new EquipmentEntity { Name = name, SortOrder = index }));
    }

    private static void SyncSpecifications(List<SpecificationEntity> rows, Dictionary<string, string>? specifications)
    {
        var wanted = (specifications ?? []).Select(pair => (Name: pair.Key, Value: pair.Value ?? string.Empty)).ToList();
        if (rows.OrderBy(row => row.SortOrder).Select(row => (row.Name, row.Value)).SequenceEqual(wanted))
        {
            return;
        }

        rows.Clear();
        rows.AddRange(wanted.Select((pair, index) => new SpecificationEntity { Name = pair.Name, Value = pair.Value, SortOrder = index }));
    }
}
