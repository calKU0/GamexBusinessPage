namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// Photos that stand in until the company adds its own. They come from Wikimedia
/// Commons under licences that allow commercial use but ask for the author and the
/// licence to be named, so every page that shows one in full also shows its credit.
/// </summary>
/// <param name="Owner">Brand and model of the machine, or the name of the service or vehicle.</param>
/// <param name="License">Null when the photo is in the public domain.</param>
public sealed record SamplePhoto(string Owner, string Path, string Author, PhotoLicense? License, string SourceUrl);

public sealed record PhotoLicense(string Name, string Url);

public static class SamplePhotos
{
    private const string Folder = "/images/samples/";
    private const string Commons = "https://commons.wikimedia.org/wiki/File:";

    private static readonly PhotoLicense Cc0 = new("CC0", "https://creativecommons.org/publicdomain/zero/1.0/deed.pl");
    private static readonly PhotoLicense By2 = new("CC BY 2.0", "https://creativecommons.org/licenses/by/2.0/deed.pl");
    private static readonly PhotoLicense By3 = new("CC BY 3.0", "https://creativecommons.org/licenses/by/3.0/deed.pl");
    private static readonly PhotoLicense By4 = new("CC BY 4.0", "https://creativecommons.org/licenses/by/4.0/deed.pl");
    private static readonly PhotoLicense BySa2 = new("CC BY-SA 2.0", "https://creativecommons.org/licenses/by-sa/2.0/deed.pl");
    private static readonly PhotoLicense BySa3 = new("CC BY-SA 3.0", "https://creativecommons.org/licenses/by-sa/3.0/deed.pl");
    private static readonly PhotoLicense BySa3Lu = new("CC BY-SA 3.0 LU", "https://creativecommons.org/licenses/by-sa/3.0/lu/deed.en");
    private static readonly PhotoLicense BySa4 = new("CC BY-SA 4.0", "https://creativecommons.org/licenses/by-sa/4.0/deed.pl");

    /// <summary>
    /// Only photos of the very same model. A machine without one keeps the
    /// placeholder rather than showing a similar machine.
    /// </summary>
    public static readonly IReadOnlyList<SamplePhoto> Machines =
    [
        new("JCB 3CX + zamiatarka/frezarka", Folder + "jcb-3cx-zamiatarka-frezarka.webp", "Aethonatic", Cc0,
            Commons + "JCB_3CX_-_5_August_2026.jpg"),
        new("JCB 4CX", Folder + "jcb-4cx.webp", "Andrey mechanik", BySa4,
            Commons + "JCB_4CX.jpg"),
        new("JCB 3CX1", Folder + "jcb-3cx.webp", "Vauxford", BySa4,
            Commons + "JCB_3CX_ECO_Backhoe_Loader_Front.jpg"),
        new("Atlas 160 Wsr", Folder + "atlas-160-wsr.webp", "Robbie Klinkenberg", BySa4,
            Commons + "ATLAS_160WSR.jpg"),
        new("Volvo ECR 235", Folder + "volvo-ecr235.webp", "Glen Wallace", BySa2,
            Commons + "Invercoe_Bridge_replacement_-_52301231081.jpg"),
        new("Volvo EC300EL", Folder + "volvo-ec300el.webp", "Glen Wallace", BySa2,
            Commons + "Invercoe_Bridge_replacement_-_52301239588.jpg"),
        new("Bobcat S76", Folder + "bobcat-s76.webp", "Ensahequ", BySa4,
            Commons + "Bobcat_S76.jpg"),
        new("Manitou MRT 2260", Folder + "manitou-mrt-2260.webp", "Bene Riobó", BySa4,
            Commons + "MRT_2260.jpg"),
        new("Hamm 13i", Folder + "hamm-hd-13i.webp", "David Howard", BySa2,
            Commons + "Road_roller_on_Stoke_Road,_Linslade_-_geograph.org.uk_-_7665277.jpg"),
        new("Vogele S800i", Folder + "vogele-super-800i.webp", "Giftzwerg 88", BySa4,
            Commons + "Bau_des_Radwegs_an_der_Hechinger_Stra%C3%9Fe_T%C3%BCbingen_20.jpg"),
        new("Vogele 1800-3i", Folder + "vogele-super-1800-3i.webp", "Globetrotter19", BySa4,
            Commons + "D%C3%A9ligasse,_V%C3%B6gele_super_1800-3i,_2025_P%C3%BCsp%C3%B6klad%C3%A1ny.jpg"),
        new("Atlas Copco", Folder + "atlas-copco.webp", "Jonn Leffmann", By4,
            Commons + "Atlas_Copco_XAS_88-10_PACE_-_Ystad_2026.jpg"),
        new("Massey Ferguson 6499", Folder + "massey-ferguson-6499.webp", "bdk", BySa3,
            Commons + "Massey_Ferguson_6499,_Kongskilde_VibroFlex_7400.jpg")
    ];

    public static readonly IReadOnlyList<SamplePhoto> Services =
    [
        new("Frezowanie nawierzchni", Folder + "frezowanie-nawierzchni.webp", "GilPe", BySa4,
            Commons + "Luxembourg,_rue_Wenceslas_1er,_fraisage_%C3%A0_froid_(101).jpg"),
        new("Kompleksowe inwestycje drogowe", Folder + "kompleksowe-inwestycje-drogowe.webp", "Krzysztof Popławski", By4,
            Commons + "Budowa_Velostrady_nr_6_-_odcinek_Katowice_Bryn%C3%B3w_-_Katowice_Bryn%C3%B3w,_proces_wyr%C3%B3wnywania.jpg"),
        new("Wykonywanie kanalizacji", Folder + "wykonywanie-kanalizacji.webp", "Falk2", BySa4,
            Commons + "J42_035_Volbedingstra%C3%9Fe,_Kanalisationsarbeiten.jpg"),
        new("Układanie kostki i obrzeży", Folder + "ukladanie-kostki-i-obrzezy.webp", "Takeaway", BySa4,
            Commons + "2016_0219_Road_resurfacing_Leidschendam_02.jpg"),
        new("Nawierzchnie bitumiczne", Folder + "nawierzchnie-bitumiczne.webp", "Arths-at", BySa4,
            Commons + "Asphaltfertiger_V%C3%B6gele_Super_800-3i_Mandlbauer_Pavers_in_Austria_05.JPG"),
        new("Oświetlenie uliczne", Folder + "oswietlenie-uliczne.webp", "Cybularny", Cc0,
            Commons + "2022_Warszawa_Jana_Paw%C5%82a_II,_wymiana_opraw_o%C5%9Bwietleniowych,_3.jpg"),
        new("Niwelacja terenu", Folder + "niwelacja-terenu.webp", "François GOGLINS", BySa4,
            Commons + "Bouteur_de_carri%C3%A8re-01.jpg"),
        new("Korytowanie", Folder + "korytowanie.webp", "Schilling Thomas", BySa4,
            Commons + "40809_Bagger.jpg"),
        new("Wykopy pod fundamenty", Folder + "wykopy-pod-fundamenty.webp", "Jwh", BySa3Lu,
            Commons + "Komatsu_PC240LC,_Chantier_Wurth,_rue_des_Romains,_Sandweiler-107.jpg"),
        new("Zbieranie humusu", Folder + "zbieranie-humusu.webp", "Maj. Thomas Piernicky, U.S. Army", null,
            Commons + "Building_the_defenses_(5496570).jpg"),
        new("Rekultywacja", Folder + "rekultywacja.webp", "Tech. Sgt. Claire Behney, U.S. Air National Guard", null,
            Commons + "201st_RED_HORSE_complete_deployment_for_training,_aid_Lithuanian_forces_(4658151).jpg"),
        new("Wykopy wąskoprzestrzenne", Folder + "wykopy-waskoprzestrzenne.webp", "Cjp24", BySa4,
            Commons + "Bobcat_328_excavator_and_truck.jpg"),
        new("Wykopy szerokoprzestrzenne", Folder + "wykopy-szerokoprzestrzenne.webp", "Michal Šurgot", By3,
            Commons + "Bagr1.jpg"),
        new("Nasypy", Folder + "nasypy.webp", "Sgt. Randis Monroe, U.S. Army", null,
            Commons + "I_Got_This_(6239686).jpg")
    ];

    public static readonly IReadOnlyList<SamplePhoto> Transport =
    [
        new("Samochody 4-osiowe", Folder + "samochody-4-osiowe.webp", "Wistula", BySa4,
            Commons + "Iveco_Trakker_410,_Garbage_transporter,_Warsaw.jpg"),
        new("Ciągniki siodłowe", Folder + "ciagniki-siodlowe.webp", "WrS.tm.pl", null,
            Commons + "The_village_of_Swolszewice_Ma%C5%82e,_reconstruction_of_the_intersection_of_Trzcianiec_Street_and_Mostowa_Street_leading_to_the_Sulejowski_Reservoir._Gmina_Tomasz%C3%B3w_Mazowiecki,_Tomaszowski_Poviat,_%C5%81%C3%B3d%C5%BA_Voivodeship,_Poland.jpg"),
        new("Naczepa niskopodwoziowa", Folder + "naczepa-niskopodwoziowa.webp", "Rab, Driver of P300NJB", By2,
            Commons + "2017-03-29_Truck_Spotting_@_The_Bp_Garage_on_the_A17_A59_Direction_Moerdijk-Holland_-_V.D._Vlist.jpg"),
        new("Laweta 3-osiowa", Folder + "laweta-3-osiowa.webp", "Joost J. Bakker", By2,
            Commons + "BAM_Hamm_HW_90B-10_from_2007_and_Bomag_BW_154AP-AM_from_2008.jpg"),
        new("Samochody 2-osiowe", Folder + "samochody-2-osiowe.webp", "Judgefloro", Cc0,
            Commons + "412Bitin,_Bay,_Laguna_San_Felix,_Santo_Tomas,_Batangas_70.jpg")
    ];

    private static readonly Dictionary<string, SamplePhoto> ByPath =
        Machines.Concat(Services).Concat(Transport).ToDictionary(photo => photo.Path, StringComparer.OrdinalIgnoreCase);

    /// <summary>The sample photo with this path, or null for the company's own photo.</summary>
    public static SamplePhoto? Find(string? path) => path is null ? null : ByPath.GetValueOrDefault(path);
}
