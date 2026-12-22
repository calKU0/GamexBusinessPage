using GamexBusinessPage.Models.Catalog;
using System.ComponentModel.DataAnnotations;

namespace GamexBusinessPage.Pages.Admin;

/// <summary>
/// What the service and transport forms share: the content of the item's own page.
/// The fields are in _OfferPageFields.cshtml.
/// </summary>
public abstract class OfferPageEditor
{
    [StringLength(200, ErrorMessage = "Nagłówek może mieć maksymalnie 200 znaków.")]
    public string? PageHeading { get; set; }

    [StringLength(300, ErrorMessage = "Opis do Google może mieć maksymalnie 300 znaków.")]
    public string? MetaDescription { get; set; }

    [StringLength(20000, ErrorMessage = "Tekst może mieć maksymalnie 20 000 znaków.")]
    public string? PageText { get; set; }

    public void ReadPageFrom(OfferItem item)
    {
        PageHeading = item.PageHeading;
        MetaDescription = item.MetaDescription;
        PageText = item.PageText;
    }

    public void WritePageTo(OfferItem item)
    {
        item.PageHeading = Clean(PageHeading);
        item.MetaDescription = Clean(MetaDescription);
        item.PageText = Clean(PageText)?.ReplaceLineEndings("\n");
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
