using GamexBusinessPage.Models.Catalog;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GamexBusinessPage.Services.Catalog;

/// <summary>
/// The catalogs as JSON files in Data/. This is the source when no database is
/// configured; with a database it is the initial import and the backup copy.
/// </summary>
public sealed class JsonCatalogStore : ICatalogStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _contentRootPath;

    public JsonCatalogStore(string contentRootPath)
    {
        _contentRootPath = contentRootPath;
    }

    public Dictionary<string, List<MachineItem>> LoadMachines() => LoadData<MachineItem>("machines.json");

    public Dictionary<string, List<ServiceItem>> LoadServices() => LoadData<ServiceItem>("services.json");

    public Dictionary<string, List<TransportItem>> LoadTransport() => LoadData<TransportItem>("transport.json");

    public List<Manufacturer> LoadManufacturers() => ManufacturerList.Load(_contentRootPath);

    public void SaveMachines(Dictionary<string, List<MachineItem>> data) => SaveData("machines.json", data);

    public void SaveServices(Dictionary<string, List<ServiceItem>> data) => SaveData("services.json", data);

    public void SaveTransport(Dictionary<string, List<TransportItem>> data) => SaveData("transport.json", data);

    public void SaveManufacturers(List<Manufacturer> manufacturers) => SaveData(ManufacturerList.FileName, manufacturers);

    private string GetDataPath(string fileName) => Path.Combine(_contentRootPath, "Data", fileName);

    private Dictionary<string, List<TItem>> LoadData<TItem>(string fileName)
    {
        var path = GetDataPath(fileName);
        if (!File.Exists(path))
        {
            return new Dictionary<string, List<TItem>>(StringComparer.OrdinalIgnoreCase);
        }

        var json = File.ReadAllText(path);
        var data = JsonSerializer.Deserialize<Dictionary<string, List<TItem>>>(json, SerializerOptions)
            ?? new Dictionary<string, List<TItem>>();

        return new Dictionary<string, List<TItem>>(data, StringComparer.OrdinalIgnoreCase);
    }

    private void SaveData<TData>(string fileName, TData data)
    {
        var path = GetDataPath(fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(data, SerializerOptions));
    }
}
