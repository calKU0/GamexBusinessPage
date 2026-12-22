using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Database;

/// <summary>Which of the three offer catalogs a category belongs to.</summary>
public enum CatalogKind
{
    Machines = 1,
    Services = 2,
    Transport = 3
}

public sealed class CategoryEntity
{
    public int Id { get; set; }

    public CatalogKind Kind { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Position on the public page, set on /admin/order.</summary>
    public int SortOrder { get; set; }
}

public sealed class MachineEntity
{
    public int Id { get; set; }

    /// <summary>Null only for archived machines, whose category may be gone.</summary>
    public int? CategoryId { get; set; }

    public CategoryEntity? Category { get; set; }

    /// <summary>Address of the machine's page. Derived from brand and model.</summary>
    public string Slug { get; set; } = string.Empty;

    public string? Brand { get; set; }

    public string? Model { get; set; }

    public string? Type { get; set; }

    public int? ProductionYear { get; set; }

    public string? Weight { get; set; }

    public string? Description { get; set; }

    public string? RentalOptions { get; set; }

    public string? Notes { get; set; }

    public int SortOrder { get; set; }

    /// <summary>
    /// Set instead of deleting the row when the machine has bookings, so their
    /// history keeps pointing at something.
    /// </summary>
    public bool IsArchived { get; set; }

    public List<MachineImageEntity> Images { get; set; } = [];

    public List<EquipmentEntity> Equipment { get; set; } = [];

    public List<SpecificationEntity> Specifications { get; set; } = [];

    /// <summary>Same rule as MachineItem.DisplayName, for rows read without the catalog.</summary>
    public string DisplayName => new MachineItem { Brand = Brand, Model = Model, Type = Type }.DisplayName;
}

public sealed class ServiceEntity
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public CategoryEntity? Category { get; set; }

    public string? Name { get; set; }

    public string? Description { get; set; }

    public string? Highlight { get; set; }

    public string? PageHeading { get; set; }

    public string? PageText { get; set; }

    public string? MetaDescription { get; set; }

    public int SortOrder { get; set; }

    public List<ServiceImageEntity> Images { get; set; } = [];
}

public sealed class TransportEntity
{
    public int Id { get; set; }

    public int CategoryId { get; set; }

    public CategoryEntity? Category { get; set; }

    public string? Vehicle { get; set; }

    public string? Description { get; set; }

    public string? WeightLimit { get; set; }

    public string? Highlight { get; set; }

    public string? PageHeading { get; set; }

    public string? PageText { get; set; }

    public string? MetaDescription { get; set; }

    public int SortOrder { get; set; }

    public List<TransportImageEntity> Images { get; set; } = [];
}

public sealed class ManufacturerEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Logo { get; set; }

    public int? LogoWidth { get; set; }

    public int? LogoHeight { get; set; }

    public int SortOrder { get; set; }
}

public sealed class MachineImageEntity : ImageEntity;

public sealed class ServiceImageEntity : ImageEntity;

public sealed class TransportImageEntity : ImageEntity;

/// <summary>A photo. Each catalog keeps its photos in a table of its own.</summary>
public abstract class ImageEntity
{
    public int Id { get; set; }

    public string Path { get; set; } = string.Empty;

    public bool IsMain { get; set; }

    public int SortOrder { get; set; }
}

public sealed class EquipmentEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}

public sealed class SpecificationEntity
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;

    public int SortOrder { get; set; }
}
