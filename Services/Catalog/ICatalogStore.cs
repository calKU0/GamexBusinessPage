using GamexBusinessPage.Models.Catalog;

namespace GamexBusinessPage.Services.Catalog;

/// <summary>
/// Where the offer lives. Categories and items come back in display order, and a
/// save replaces a whole catalog - the contract the admin pages were written for.
/// </summary>
public interface ICatalogStore
{
    Dictionary<string, List<MachineItem>> LoadMachines();

    Dictionary<string, List<ServiceItem>> LoadServices();

    Dictionary<string, List<TransportItem>> LoadTransport();

    List<Manufacturer> LoadManufacturers();

    void SaveMachines(Dictionary<string, List<MachineItem>> data);

    void SaveServices(Dictionary<string, List<ServiceItem>> data);

    void SaveTransport(Dictionary<string, List<TransportItem>> data);

    void SaveManufacturers(List<Manufacturer> manufacturers);
}
