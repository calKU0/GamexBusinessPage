namespace GamexBusinessPage.Models.Catalog;

/// <summary>
/// What a category page says about its category: which jobs it is for and how to
/// choose. Without it the pages differ only in the list of machines, and Google has
/// little reason to show one for "wynajem koparki".
/// </summary>
/// <param name="Lead">The paragraph under the heading.</param>
/// <param name="Description">The meta description, at most 160 characters.</param>
/// <param name="Text">The sections below the list, in the format of <see cref="PageText"/>.</param>
/// <param name="Title">Page title, where the one built from the name reads badly.</param>
/// <param name="Heading">Beginning and highlighted end of the heading, likewise.</param>
public sealed record CategoryText(string Lead, string Description, string Text, string? Title = null, (string Start, string End)? Heading = null)
{
    // By the category's part of the address, which stays the same when only the
    // spelling of the name changes ("Koparko ładowarki", "Koparko-ładowarki").
    private static readonly Dictionary<string, CategoryText> Texts = new()
    {
        ["koparki"] = new(
            "Koparki kołowe i gąsienicowe od 17 do 35 ton, z operatorem. Kopią fundamenty, rowy i kanalizację, a te największe pracują przy drogach, zbiornikach i dużych wykopach. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Wynajem koparek z operatorem w Olkuszu: kołowe 17–18 t i gąsienicowe 27–35 t. Fundamenty, rowy, kanalizacja, duże wykopy. Podpowiemy, którą wybrać.",
            """
            ## Do czego zamawia się koparkę

            - [wykopy pod fundamenty](/oferta/uslugi/wykopy-pod-fundamenty) domów, hal i budynków gospodarczych,
            - rowy, [kanalizację](/oferta/uslugi/wykonywanie-kanalizacji) i wodociągi,
            - [duże wykopy](/oferta/uslugi/wykopy-szerokoprzestrzenne) pod zbiorniki, place i drogi,
            - [zdejmowanie humusu](/oferta/uslugi/zbieranie-humusu) i ładowanie ziemi na wywrotki,
            - profilowanie skarp i czyszczenie rowów.

            ## Koparka kołowa czy gąsienicowa

            Kołowa dojeżdża na budowę sama, drogą publiczną. Najlepiej sprawdza się tam, gdzie robota codziennie przesuwa się dalej: przy wodociągu, kanalizacji albo rowie wzdłuż drogi.

            Gąsienicowa lepiej trzyma się na miękkim gruncie i szybciej przerabia duże ilości ziemi. Trzeba ją jednak przywieźć, więc opłaca się bardziej, gdy ma stać w jednym miejscu dłużej niż kilka godzin.

            ## Jak dobrać wielkość

            - 17–18 ton: fundamenty, sieci i rowy, czyli większość zwykłych robót,
            - 27 ton z krótkim tyłem: praca na jednym pasie jezdni, przy budynku albo murze,
            - 35 ton: duże wykopy, w których liczy się ilość wywiezionej ziemi.

            Na ciasnej działce lepsza będzie [midikoparka](/oferta/wypozyczenie-maszyn/midikoparki) o masie 5 ton, a do ogrodu lub za wąską bramę [minikoparka](/oferta/wypozyczenie-maszyn/minikoparki).

            ## Co podać do wyceny

            Wymiary wykopu, rodzaj gruntu, jeśli go znasz, i to, czy ziemia zostaje na miejscu, czy trzeba ją wywieźć. Napisz też, jak wygląda dojazd. Na tej podstawie dobierzemy maszynę i łyżki. Wywóz możemy zrobić [własnymi wywrotkami](/oferta/transport/materialy-sypkie).
            """),

        ["minikoparki"] = new(
            "Minikoparki o masie 1,7 i 1,9 tony, z operatorem. Wjeżdżają do ogrodu, na podwórko i między budynki, a gumowe gąsienice oszczędzają kostkę i trawnik. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Wynajem minikoparki z operatorem w Olkuszu: 1,7 i 1,9 t, rozsuwane podwozie, gumowe gąsienice. Przyłącza, drenaż, ogród, wąskie wjazdy. Sprawdź modele.",
            """
            ## Do czego wystarczy minikoparka

            - [wykopy pod kable, wodę i kanalizację](/oferta/uslugi/wykopy-waskoprzestrzenne) przy domu,
            - drenaż i odprowadzenie deszczówki,
            - fundament pod ogrodzenie, altanę albo mały garaż,
            - prace w ogrodzie: wyrównanie terenu, skarpy, doły pod większe rośliny,
            - kopanie między budynkami, gdzie większa maszyna nie wjedzie.

            ## Czy zmieści się przez bramę

            Podwozie jest rozsuwane. Złożona minikoparka przejeżdża przez wąski wjazd, a przed kopaniem rozstawia gąsienice szerzej i stoi stabilnie. Zmierz najwęższe miejsce na całej trasie, nie tylko samą bramę, i podaj nam wymiar. Sprawdzimy go, zanim przyjedziemy.

            ## Mniejsza czy większa

            Oba modele są podobnej wielkości. Cięższy o 200 kg ma trochę większy zasięg i udźwig, więc lepiej radzi sobie w zbitym gruncie. Ma też szybkozłącze, przydatne, gdy w ciągu dnia kilka razy zmienia się łyżkę.

            Do szamba, zbiornika na deszczówkę albo fundamentów domu minikoparka jest zwykle za mała. Wtedy lepsza będzie [midikoparka](/oferta/wypozyczenie-maszyn/midikoparki) o masie 5 ton albo [koparko-ładowarka](/oferta/wypozyczenie-maszyn/koparko-ladowarki).

            ## Co podać do wyceny

            Długość i głębokość wykopu, szerokość wjazdu i to, co zrobić z ziemią. Zaznacz, gdzie biegną rury i kable, jeśli to wiesz. Przy pracy blisko domu pomaga zwykłe zdjęcie z telefonu.
            """),

        ["koparko-ladowarki"] = new(
            "Koparko-ładowarki JCB 3CX i 4CX z operatorem. Z tyłu kopią, z przodu ładują, spychają i równają, więc na mniejszej budowie jedna maszyna załatwia całą robotę ziemną. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Wynajem koparko-ładowarki JCB 3CX i 4CX z operatorem w Olkuszu. Wykopy, zasypywanie, załadunek, zamiatarka, frezarka i młot. Sprawdź, którą wybrać.",
            """
            ## Do czego zamawia się koparko-ładowarkę

            - wykopy pod wodociąg, kanalizację i kable razem z zasypaniem,
            - ładowanie ziemi i gruzu na wywrotkę,
            - [niwelacja terenu](/oferta/uslugi/niwelacja-terenu) i rozplantowanie ziemi,
            - [korytowanie](/oferta/uslugi/korytowanie) pod podjazd lub drogę,
            - drobne naprawy nawierzchni: frezowanie, skuwanie betonu, zamiatanie.

            ## 3CX czy 4CX

            Na suchą, płaską działkę wystarczy zwykle 3CX. Model 4CX ma cztery równe koła i napęd na wszystkie, więc pewniej jedzie w błocie i na pochyłym terenie. Warto go zamówić także wtedy, gdy maszyna ma cały dzień przechodzić od kopania do ładowania i z powrotem.

            ## Osprzęt

            Z tyłu zakładamy wąską albo szeroką łyżkę kopiącą lub łyżkę skarpową. Z przodu pracuje łyżka 4w1, która ładuje, spycha i chwyta. Do robót drogowych jedną z maszyn 3CX można wyposażyć w zamiatarkę, frezarkę 40 cm albo młot. Powiedz przy zamówieniu, co jest do zrobienia, żebyśmy zabrali właściwy osprzęt.

            ## Kiedy lepsza będzie inna maszyna

            Do głębokich i dużych wykopów lepiej wziąć [koparkę](/oferta/wypozyczenie-maszyn/koparki). Koparko-ładowarka waży 8–9 ton i potrzebuje miejsca na obrót, więc do ogrodu lub za wąską bramę wyślemy raczej [minikoparkę](/oferta/wypozyczenie-maszyn/minikoparki).
            """),

        ["walce"] = new(
            "Walce drogowe od 4 do 8,5 tony, z operatorem: mały tandemowy, tandemowy z dzielonymi bębnami i kombinowany z gumowymi kołami. Do asfaltu i podbudów. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Wynajem walca drogowego z operatorem w Olkuszu: 4, 7 i 8,5 t, wibracja lub oscylacja. Asfalt, podbudowy, parkingi i drogi. Zobacz, który walec wybrać.",
            """
            ## Do jakich robót

            - [układanie asfaltu](/oferta/uslugi/nawierzchnie-bitumiczne) na drogach, placach i parkingach,
            - zagęszczanie podbudowy pod drogę lub plac,
            - chodniki, ścieżki i zjazdy do posesji,
            - naprawy nawierzchni po przekopach.

            ## Jak dobrać wielkość walca

            - 4 tony: chodniki, zjazdy, drogi osiedlowe i łatanie nawierzchni,
            - 7 ton z dzielonymi bębnami: ronda, skrzyżowania i place z łukami, bo na zakręcie nie marszczy świeżej masy,
            - 8,5 tony, kombinowany: dłuższe odcinki dróg i place, na których gumowe koła zamykają powierzchnię po stalowym bębnie.

            ## Wibracja czy oscylacja

            Wibracja uderza w podłoże pionowo i dobrze sprawdza się na otwartych odcinkach oraz przy grubszych warstwach. Oscylacja działa ruchem w przód i w tył, więc drgania słabiej przenoszą się na otoczenie. Wybieramy ją przy budynkach, na mostach i nad instalacjami w ziemi. Powiedz nam, co stoi obok i co jest pod spodem.

            ## Walec, zagęszczarka czy cała ekipa

            W wąskim wykopie i pod kostkę na podjeździe walec się nie przyda, tam lepsza jest [zagęszczarka](/oferta/wypozyczenie-maszyn/zageszczarki). Do asfaltu potrzebna jest też [rozkładarka](/oferta/wypozyczenie-maszyn/rozkladarki-asfaltu). Możesz wynająć obie maszyny z operatorami albo zlecić nam [całą nawierzchnię](/oferta/uslugi/kompleksowe-inwestycje-drogowe).
            """),

        ["materialy-sypkie"] = new(
            "Kruszywo, piasek, ziemię i gruz wozimy wywrotkami po 17 ton i ciągnikami siodłowymi po 26 ton. Dowozimy materiał na budowę i wywozimy urobek, własnymi samochodami. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Transport materiałów sypkich w Olkuszu: kruszywo, piasek, ziemia i gruz. Wywrotki 17 t i zestawy 26 t, dowóz na budowę i wywóz ziemi. Własne samochody.",
            """
            ## Co wozimy

            - piasek, pospółkę i kruszywo na podbudowy,
            - ziemię z wykopów i [humus](/oferta/uslugi/zbieranie-humusu),
            - gruz po rozbiórkach,
            - destrukt po [frezowaniu asfaltu](/oferta/uslugi/frezowanie-nawierzchni).

            ## Wywrotka czy ciągnik siodłowy

            [Czteroosiowa wywrotka](/oferta/transport/samochody-4-osiowe) zabiera 17 ton, czyli około 10 m³ piasku. Potrzebuje mniej miejsca do zawrócenia i lepiej radzi sobie na nieutwardzonym placu, dlatego zwykle jeździ na budowy domów.

            [Ciągnik siodłowy z naczepą](/oferta/transport/ciagniki-siodlowe) zabiera 26 ton. Opłaca się przy dużych ilościach i dłuższej trasie, ale musi mieć twardy dojazd i szeroką bramę.

            ## Ile zamówić

            Pomnóż powierzchnię przez grubość warstwy. Na 100 m² podbudowy o grubości 30 cm potrzeba 30 m³ zagęszczonego kruszywa, czyli około 55–60 ton. To cztery kursy wywrotką albo trzy ciągnikiem siodłowym. Nie musisz liczyć sam, wystarczą nam wymiary.

            ## Dowóz razem z robotą

            Możemy tylko przywieźć materiał albo zająć się też resztą: załadować ziemię [koparką](/oferta/wypozyczenie-maszyn/koparki), rozłożyć kruszywo i je zagęścić. Przy [niwelacji](/oferta/uslugi/niwelacja-terenu) i wykopach wywóz ziemi od razu wliczamy w plan prac, więc budowa nie stoi.
            """,
            "Transport kruszywa, piasku i ziemi – Olkusz | GAMEX",
            ("Transport kruszywa,", "piasku i ziemi – Olkusz")),

        ["transport-niskopodwoziowy-i-laweta"] = new(
            "Przewozimy maszyny budowlane, rolnicze i inne ciężkie ładunki: lawetą do 13 ton i naczepą niskopodwoziową do 25 ton. Własne zestawy i kierowcy. Olkusz i okolice, Małopolska, Śląsk, Świętokrzyskie.",
            "Transport maszyn budowlanych i rolniczych w Olkuszu: laweta do 13 t i naczepa niskopodwoziowa do 25 t. Sprawdź, czym pojedzie Twoja maszyna.",
            """
            ## Laweta czy naczepa niskopodwoziowa

            Decyduje przede wszystkim masa, a potem wysokość. [Laweta 3-osiowa](/oferta/transport/laweta-3-osiowa) jest krótsza i łatwiej wjedzie w ciasne miejsce. [Naczepa niskopodwoziowa](/oferta/transport/naczepa-niskopodwoziowa) zabiera cięższe i wyższe maszyny, bo jej platforma jest nisko nad drogą.

            ## Co czym pojedzie

            - minikoparka, około 2 ton: laweta,
            - midikoparka, 5 ton: laweta,
            - koparko-ładowarka, 8–9 ton: laweta,
            - mały i średni walec, 4–8,5 tony: laweta,
            - koparka kołowa, 17–18 ton: naczepa,
            - rozkładarka lub frezarka, 20–25 ton: naczepa.

            Przy cięższych maszynach zadzwoń. Powiemy, czy i jak da się je przewieźć.

            ## Czyje maszyny wozimy

            Swoje, bo dowozimy sprzęt z [wypożyczalni](/oferta/wypozyczenie-maszyn), i Twoje: między budowami, do serwisu albo po zakupie. Maszyna, która nie jeździ, też wchodzi w grę, ale musimy o tym wiedzieć wcześniej, bo inaczej się ją ładuje.

            ## Co podać do wyceny

            Markę i model albo masę i wymiary, miejsce odbioru, miejsce dostawy i termin. Dodaj, czy maszyna jest na chodzie i czy ma założony osprzęt. Ładunek szerszy lub cięższy, niż pozwalają przepisy, wymaga zezwolenia, a na nie trzeba poczekać.
            """,
            "Transport maszyn: laweta i niskopodwozie – Olkusz | GAMEX",
            ("Transport maszyn", "lawetą i naczepą niskopodwoziową")),
    };

    /// <summary>Null for a category without its own text, such as one added in the admin panel.</summary>
    public static CategoryText? For(string? categoryKey) =>
        categoryKey is null ? null : Texts.GetValueOrDefault(MachineCatalog.BuildSlug(categoryKey));

    public static IReadOnlyCollection<string> Slugs => Texts.Keys;
}
