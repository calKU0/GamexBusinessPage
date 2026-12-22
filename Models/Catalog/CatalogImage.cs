using System.Text.Json.Serialization;

namespace GamexBusinessPage.Models.Catalog;

public sealed class CatalogImage
{
    [JsonPropertyName("main")]
    public bool IsMain { get; set; }

    [JsonPropertyName("path")]
    public string? Path { get; set; }
}
