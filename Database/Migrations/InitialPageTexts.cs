namespace GamexBusinessPage.Database.Migrations;

/// <summary>
/// The first version of the service and transport pages, written into the database by
/// the AddOfferPages migration. That runs once, so from then on the texts live in the
/// database and are edited in the admin panel. Changing them here has no effect.
/// </summary>
internal static class InitialPageTexts
{
    internal sealed record Page(string Name, string Heading, string MetaDescription, string Text);

    /// <summary>The text on the listing card. Replaced only while it still reads as it did, so an edited one stays.</summary>
    internal sealed record Card(string Name, string Previous, string Text);

    internal static readonly Card[] Cards =
    [
        new("Frezowanie nawierzchni",
            "Usuwanie zużytych warstw asfaltu i przygotowanie pod nowe nawierzchnie.",
            "Zdejmujemy zużyty asfalt frezarką o szerokości 1,5 m i od razu wywozimy destrukt. Jezdnia jest gotowa pod nową warstwę."),
        new("Kompleksowe inwestycje drogowe",
            "Pełna realizacja inwestycji od przygotowania terenu po odbiór nawierzchni.",
            "Drogi, parkingi i place: od zdjęcia humusu po gotową nawierzchnię. Jeden wykonawca, własny sprzęt i transport."),
        new("Wykonywanie kanalizacji",
            "Budowa kanalizacji deszczowej i sanitarnej z nowoczesnymi rozwiązaniami.",
            "Kanalizacja deszczowa i sanitarna: wykop, rury, studnie, zasypanie i odtworzenie nawierzchni."),
        new("Układanie kostki i obrzeży",
            "Profesjonalne brukowanie placów, chodników i alejek z estetycznym wykończeniem.",
            "Podjazdy, chodniki, parkingi i place z kostki brukowej, razem z podbudową, krawężnikami i obrzeżami."),
        new("Nawierzchnie bitumiczne",
            "Układanie nowych nawierzchni asfaltowych na drogach, parkingach i dojazdach.",
            "Asfalt na drogach, parkingach i dojazdach. Własne walce i rozkładarki, które kładą pas od 1,2 do 7 m."),
        new("Oświetlenie uliczne",
            "Wykonanie oświetlenia drogowego zapewniającego bezpieczeństwo.",
            "Oświetlenie ulic, parkingów i chodników. Kopiemy pod kable i słupy, a potem odtwarzamy nawierzchnię."),
        new("Niwelacja terenu",
            "Precyzyjne wyrównanie gruntu pod inwestycje budowlane i drogowe.",
            "Wyrównujemy działki pod dom, ogród, plac lub drogę. Nadmiar ziemi wywozimy, brakującą dowozimy."),
        new("Korytowanie",
            "Usuwanie warstw gruntu pod przyszłe nawierzchnie i konstrukcje drogowe.",
            "Wybieramy grunt pod drogę, podjazd, parking lub kostkę, wywozimy ziemię i zagęszczamy dno."),
        new("Wykopy pod fundamenty",
            "Wykopy pod domy, hale i obiekty przemysłowe z zachowaniem norm.",
            "Wykopy pod domy, garaże i hale. Zdejmujemy humus, kopiemy pod ławy lub płytę i wywozimy ziemię."),
        new("Zbieranie humusu",
            "Zdejmowanie warstwy urodzajnej ziemi przed rozpoczęciem prac ziemnych.",
            "Zdejmujemy żyzną warstwę ziemi przed budową. Odkładamy ją na działce albo wywozimy."),
        new("Rekultywacja",
            "Przywracanie terenom zielonym ich funkcjonalności po pracach budowlanych.",
            "Porządkujemy teren po budowie: wyrównujemy koleiny, formujemy skarpy i rozkładamy humus pod trawę."),
        new("Wykopy wąskoprzestrzenne",
            "Dokładne wykopy pod instalacje w trudnym terenie i przy ograniczonej przestrzeni.",
            "Rowy pod wodę, kanalizację, gaz i kable. Minikoparka wjedzie tam, gdzie większy sprzęt się nie zmieści."),
        new("Wykopy szerokoprzestrzenne",
            "Szerokie wykopy pod obiekty inżynieryjne, zbiorniki i duże fundamenty.",
            "Duże wykopy pod hale, piwnice, zbiorniki i drogi. Koparki do 35 ton i wywóz własnymi samochodami."),
        new("Nasypy",
            "Tworzenie nasypów drogowych i budowlanych wraz z odpowiednim zagęszczeniem.",
            "Nasypy pod drogi, place i budynki. Dowozimy grunt, układamy go warstwami, zagęszczamy i profilujemy skarpy."),
        new("Samochody 4-osiowe",
            "Sprawny transport kruszyw, piasku i ziemi na place budowy.",
            "Wywrotki do piasku, kruszywa, ziemi i gruzu. Dobre na budowy domów i nieutwardzone place."),
        new("Ciągniki siodłowe",
            "Transport dużych ilości materiałów sypkich w krótkim czasie.",
            "Kruszywo, piasek i ziemia w dużych ilościach. Mniej kursów i niższy koszt jednej tony."),
        new("Naczepa niskopodwoziowa",
            "Bezpieczny przewóz maszyn budowlanych i gabarytów.",
            "Przewóz koparek, walców, rozkładarek i innych ciężkich maszyn własnym zestawem z niską platformą."),
        new("Laweta 3-osiowa",
            "Elastyczny transport mniejszych maszyn i urządzeń.",
            "Przewóz minikoparek, koparko-ładowarek, małych walców i maszyn rolniczych, także przy ciasnym dojeździe."),
        new("Samochody 2-osiowe",
            "Transport z rozładunkiem dzięki HDS — idealne na place budowy.",
            "Samochód z żurawiem HDS przywozi palety, kręgi, stal lub krawężniki i sam je rozładowuje.")
    ];

    internal static readonly Page[] Services =
    [
        new("Frezowanie nawierzchni",
            "Frezowanie asfaltu i nawierzchni – Olkusz",
            "Frezowanie asfaltu na drogach, ulicach i parkingach. Frezarka Wirtgen 1,5 m, do 30 cm głębokości, wywóz destruktu. Olkusz, Małopolska, Śląsk.",
            """
            Zdejmujemy zużyty asfalt przed położeniem nowego. Pracujemy własną frezarką drogową, a destrukt od razu zabieramy wywrotkami, więc jezdnia po frezowaniu jest gotowa do dalszych robót.

            ## Po co frezować, zamiast kłaść nową warstwę na starą

            Każda warstwa położona na starym asfalcie podnosi jezdnię. Po kilku remontach studzienki i krawężniki zostają w dołkach, a woda przestaje spływać do wpustów. Frezowanie zdejmuje tylko tyle, ile trzeba, wyrównuje koleiny i przywraca spadki.

            Sfrezowana powierzchnia jest szorstka, dzięki czemu nowa warstwa lepiej się z nią wiąże.

            ## Czym pracujemy

            - [Wirtgen W150Fi](/oferta/wypozyczenie-maszyn/wirtgen-w150-fi): szerokość frezowania 1,5 m, głębokość do 30 cm. Na ulice, drogi osiedlowe i parkingi.
            - [JCB 3CX z frezarką 40 cm](/oferta/wypozyczenie-maszyn/jcb-3cx-zamiatarkafrezarka): na łaty, pasy po przekopach i miejsca, w których duża frezarka się nie zmieści. Ta sama maszyna ma zamiatarkę 2,75 m do sprzątania po frezowaniu.

            Możesz zlecić samo frezowanie albo cały remont razem z [ułożeniem nowej nawierzchni bitumicznej](/oferta/uslugi/nawierzchnie-bitumiczne).

            ## Co się dzieje z destruktem

            Frezarka podaje destrukt przenośnikiem prosto na samochód. To nadal dobry materiał: można go wykorzystać na podbudowy, pobocza i drogi dojazdowe zamiast wozić na składowisko. Jeśli chcesz zostawić go u siebie, powiedz o tym przy zamówieniu.

            ## Sam wierzch czy głębiej

            Jeśli asfalt jest tylko starty i nierówny, wystarczy zdjąć kilka centymetrów i położyć nową warstwę. Gdy pęknięcia układają się w siatkę, a jezdnia miejscami się zapada, problem leży pod spodem. Wymiana samego wierzchu pomoże wtedy na krótko. Trzeba sfrezować głębiej, poprawić podbudowę i dopiero na niej układać [nową nawierzchnię](/oferta/uslugi/nawierzchnie-bitumiczne).

            Frezować można też sam fragment: zjazd, pas przy krawężniku albo miejsce, w którym nowa warstwa ma się równo połączyć ze starą.

            ## Co podać do wyceny

            Wystarczy miejsce, długość i szerokość odcinka oraz grubość warstwy do zdjęcia. Jeżeli grubości nie znasz, opisz stan nawierzchni albo przyślij zdjęcie e-mailem. Napisz też, czy robota musi iść przy ruchu.
            """),

        new("Kompleksowe inwestycje drogowe",
            "Budowa dróg, parkingów i placów – Olkusz",
            "Budowa i remonty dróg, parkingów i placów manewrowych: roboty ziemne, podbudowa, odwodnienie, asfalt lub kostka. Jeden wykonawca od 1994 roku. Olkusz.",
            """
            Bierzemy zadanie drogowe w całości: od zdjęcia humusu i korytowania, przez podbudowę i odwodnienie, po warstwę ścieralną, kostkę i krawężniki. Drogi budujemy od 1994 roku.

            ## Co wchodzi w zakres

            - [zdjęcie humusu](/oferta/uslugi/zbieranie-humusu), [niwelacja](/oferta/uslugi/niwelacja-terenu) i [korytowanie](/oferta/uslugi/korytowanie),
            - [kanalizacja deszczowa](/oferta/uslugi/wykonywanie-kanalizacji) i odwodnienia liniowe,
            - podbudowa z kruszywa,
            - [nawierzchnia asfaltowa](/oferta/uslugi/nawierzchnie-bitumiczne) albo [kostka brukowa](/oferta/uslugi/ukladanie-kostki-i-obrzezy),
            - krawężniki, chodniki, zjazdy i [oświetlenie uliczne](/oferta/uslugi/oswietlenie-uliczne).

            Bierzemy też samo przygotowanie terenu, jeśli dalszą część robi ktoś inny.

            ## Dla kogo pracujemy

            Realizowaliśmy zadania dla samorządów, spółdzielni mieszkaniowych, deweloperów i firm budowlanych: drogi gminne, powiatowe i wojewódzkie, chodniki, parkingi, place manewrowe. Przyjmujemy też mniejsze zlecenia, na przykład drogę dojazdową do domu albo plac przy hali.

            Dokumentację odbiorową przygotowujemy w komplecie, a referencje wysyłamy na życzenie.

            ## Dlaczego jeden wykonawca

            Przy robotach drogowych najwięcej czasu ucieka między etapami, kiedy jedna ekipa skończyła, a druga jeszcze nie dojechała. Maszyny, operatorów i [transport](/oferta/transport) mamy własne. Koparka, rozkładarka i walce są na miejscu wtedy, gdy przychodzi na nie kolej, a za jakość i termin odpowiada jedna firma.

            ## Kolejność robót

            - wytyczenie i zabezpieczenie terenu,
            - zdjęcie humusu i korytowanie,
            - wszystko, co idzie pod ziemię: kanalizacja, odwodnienie, kable,
            - podbudowa układana i zagęszczana warstwami,
            - krawężniki i obrzeża,
            - nawierzchnia,
            - pobocza, skarpy i [uporządkowanie terenu](/oferta/uslugi/rekultywacja).

            Ta kolejność oszczędza pieniądze. Rura albo kabel dołożone po ułożeniu asfaltu oznaczają cięcie nowej nawierzchni.

            ## Jak zacząć

            Jeśli masz projekt lub przedmiar, przygotujemy wycenę na jego podstawie. Jeśli dopiero planujesz inwestycję, opisz teren, przeznaczenie drogi albo placu i to, jakie samochody będą po nim jeździć. Od obciążenia zależy grubość podbudowy, a od niej w dużej mierze koszt.
            """),

        new("Wykonywanie kanalizacji",
            "Kanalizacja deszczowa i sanitarna – Olkusz",
            "Budowa kanalizacji deszczowej i sanitarnej: wykop, podsypka, rury, studnie, zasypka i odtworzenie nawierzchni. Własne koparki i transport. Olkusz.",
            """
            Budujemy kanalizację deszczową i sanitarną razem z całą robotą ziemną: wykopem, podsypką, zasypaniem i zagęszczeniem. Po ułożeniu rur możemy też odtworzyć nawierzchnię, więc nie zostajesz z rozkopaną drogą.

            ## Jak wygląda robota

            - wytyczenie trasy i sprawdzenie, co już leży w ziemi,
            - [wykop wąskoprzestrzenny](/oferta/uslugi/wykopy-waskoprzestrzenne) z zachowaniem spadku,
            - podsypka, ułożenie rur i ustawienie studni,
            - zasypanie warstwami i zagęszczenie każdej z nich,
            - odtworzenie asfaltu, kostki albo terenu zielonego.

            Najwięcej zależy od spadku i zasypki. Zbyt mały spadek oznacza zamulanie, a źle zagęszczony wykop po roku lub dwóch siada razem z nawierzchnią.

            ## Czym kopiemy

            Do wąskich miejsc między budynkami i na posesjach bierzemy [minikoparki](/oferta/wypozyczenie-maszyn/minikoparki), do przyłączy i krótszych odcinków [koparko-ładowarki](/oferta/wypozyczenie-maszyn/koparko-ladowarki), a wzdłuż dróg [koparki kołowe](/oferta/wypozyczenie-maszyn/koparki), które same przejeżdżają na kolejny odcinek. Kręgi i studnie betonowe przywozimy i ustawiamy [samochodem z HDS](/oferta/transport/samochody-2-osiowe).

            ## Deszczówka przy drogach i placach

            Kanalizację deszczową, wpusty i odwodnienia liniowe robimy też jako część [budowy drogi lub parkingu](/oferta/uslugi/kompleksowe-inwestycje-drogowe). Wtedy od początku pasują do spadków nawierzchni.

            ## Deszczowa i sanitarna to dwie osobne sieci

            Ścieki z domu płyną do kanalizacji sanitarnej, a woda z dachu, podjazdu i placu do deszczowej, na przykład do zbiornika albo studni chłonnej. Deszczówki nie wolno wpuszczać do sieci sanitarnej, bo przy ulewie potrafi ją przepełnić i cofnąć ścieki do budynków.

            Obie instalacje można jednak położyć w czasie jednych robót. Teren rozkopuje się wtedy raz, a koparka przyjeżdża jeden raz.

            ## Co przygotować do wyceny

            Najlepiej projekt lub mapę z trasą. Podaj też długość odcinka, głębokość i to, co jest na wierzchu: grunt, kostka czy asfalt. Jeżeli wiesz o gazie, wodzie albo kablach na trasie, uprzedź nas o nich.
            """),

        new("Układanie kostki i obrzeży",
            "Układanie kostki brukowej i obrzeży – Olkusz",
            "Kostka brukowa na podjazdy, chodniki, parkingi i place. Korytowanie, podbudowa, krawężniki i obrzeża u jednego wykonawcy. Olkusz i okolice.",
            """
            Układamy kostkę brukową na chodnikach, placach, parkingach i podjazdach, razem z krawężnikami i obrzeżami. Podłoże też przygotowujemy sami, własnymi maszynami.

            ## Trwałość zależy od tego, czego nie widać

            Kostka, która po dwóch zimach faluje i ma koleiny, prawie zawsze leży na zbyt cienkiej albo słabo zagęszczonej podbudowie. Dlatego zaczynamy od [korytowania](/oferta/uslugi/korytowanie), potem układamy kruszywo warstwami i każdą z nich zagęszczamy. Pracujemy między innymi zagęszczarką [Bomag BPR 60/65 D](/oferta/wypozyczenie-maszyn/bomag-bpr-6065-d) o masie 460 kg, która pokazuje, kiedy warstwa jest już dobrze ubita.

            ## Co robimy

            - podjazdy i dojścia do domów,
            - chodniki, alejki i zjazdy,
            - parkingi i place przy firmach, sklepach i blokach,
            - krawężniki, obrzeża i odwodnienia liniowe.

            Obrzeża i krawężniki trzymają całość w ryzach. Bez nich skrajne rzędy rozjeżdżają się na boki, a za nimi reszta.

            ## Podjazd a parking to inna robota

            Pod samochód osobowy wystarczy lżejsza konstrukcja niż pod plac, na który wjeżdżają dostawczaki albo ciężarówki. Przy wycenie zapytamy więc, co będzie po kostce jeździć i dokąd ma spływać woda. Od tego zależy grubość kostki, podbudowy i spadki.

            ## Kostka się zapadła? Nie zawsze trzeba kupować nową

            Jeśli kostka jest cała, a tylko siadła albo faluje, zwykle da się ją zdjąć, poprawić podbudowę i ułożyć jeszcze raz. Płaci się wtedy za robotę i kruszywo, nie za nowy materiał. Trzeba tylko ustalić, dlaczego się zapadła: za cienka podbudowa, źle zasypany [wykop pod rurę](/oferta/uslugi/wykopy-waskoprzestrzenne) czy woda, która nie ma dokąd odpłynąć. Bez usunięcia przyczyny problem wróci.

            ## Co podać do wyceny

            Powierzchnię w metrach kwadratowych, przeznaczenie i to, co jest tam teraz: trawnik, stary beton czy szuter. Napisz też, czy kostkę masz już kupioną.
            """),

        new("Nawierzchnie bitumiczne",
            "Układanie asfaltu na drogach i placach – Olkusz",
            "Układanie nawierzchni asfaltowych: drogi, parkingi, place, ścieżki i dojazdy. Własne rozkładarki od 1,2 do 7 m i walce drogowe. Olkusz, Małopolska, Śląsk.",
            """
            Układamy nawierzchnie asfaltowe na drogach, parkingach, placach i dojazdach. Mamy własne rozkładarki i walce, od małych na chodnik po takie, które kładą całą szerokość jezdni.

            ## Sprzęt dobrany do szerokości

            - [Vögele 1800-3i](/oferta/wypozyczenie-maszyn/vogele-1800-3i): od 2,55 do 5 m, z poszerzeniami do 7 m. Na drogi, place i duże parkingi.
            - [Vögele S800i](/oferta/wypozyczenie-maszyn/vogele-s800i): od 1,2 do 2,2 m, z poszerzeniami do 3,5 m. Na ścieżki, chodniki, zjazdy i pasy po przekopach.
            - [Walce drogowe](/oferta/wypozyczenie-maszyn/walce) od 4 do 8,5 t, stalowe i kombinowane, z wibracją lub oscylacją.

            Im mniej przejazdów rozkładarki, tym mniej spoin podłużnych, a to spoiny najszybciej pękają i wpuszczają wodę pod nawierzchnię.

            ## Od czego zależy trwałość

            Asfalt jest tak dobry, jak to, na czym leży. Na słabej podbudowie popęka niezależnie od grubości. Dlatego przed układaniem sprawdzamy podłoże, a gdy trzeba, robimy [korytowanie](/oferta/uslugi/korytowanie) i podbudowę z kruszywa. Przy remoncie zaczynamy od [frezowania starej warstwy](/oferta/uslugi/frezowanie-nawierzchni).

            Masa musi zostać zagęszczona, zanim ostygnie. Rozkładarka i walec pracują więc jeden za drugim, a brzegi warstwy dociska się osobno, żeby się nie kruszyły.

            ## Gdzie pracujemy

            Robimy drogi gminne i osiedlowe, parkingi, place manewrowe przy firmach i dojazdy do posesji. Olkusz i powiat olkuski to nasz codzienny teren, dojeżdżamy też w głąb Małopolski, na Śląsk i do Świętokrzyskiego.

            ## Asfalt czy kostka

            Asfalt układa się szybciej, jest równy i cichy, a przy dużej powierzchni zwykle wychodzi taniej. Dobrze sprawdza się na drogach, długich dojazdach i placach. [Kostkę](/oferta/uslugi/ukladanie-kostki-i-obrzezy) łatwiej rozebrać i ułożyć z powrotem, więc ma sens tam, gdzie pod spodem biegną instalacje, oraz na małych podjazdach i chodnikach.

            Asfaltu nie kładzie się w deszczu ani na zamarzniętym podłożu. Roboty planowane na sezon lepiej więc umówić z wyprzedzeniem.

            ## Co podać do wyceny

            Długość i szerokość albo powierzchnię, przeznaczenie oraz stan obecny: grunt, tłuczeń czy stary asfalt. Napisz też, czy dojedzie tam ciężarówka z masą.
            """),

        new("Oświetlenie uliczne",
            "Oświetlenie uliczne i drogowe – Olkusz",
            "Oświetlenie ulic, parkingów i chodników razem z robotami ziemnymi: wykopy pod kable i słupy, odtworzenie nawierzchni. GAMEX Olkusz, wycena bezpłatna.",
            """
            Wykonujemy oświetlenie drogowe przy ulicach, parkingach i chodnikach. Najczęściej łączymy je z budową lub remontem drogi, bo wtedy teren rozkopuje się tylko raz.

            ## Dlaczego warto zrobić je razem z drogą

            Kable i fundamenty słupów są pod ziemią. Jeśli oświetlenie powstaje po ułożeniu asfaltu albo kostki, trzeba ciąć nową nawierzchnię i ją łatać, a takie miejsca siadają i pękają jako pierwsze. Przy wspólnej robocie wykopy powstają przed podbudową, a słupy od razu pasują do krawężników i zjazdów.

            ## Roboty ziemne po naszej stronie

            - [wykopy pod kable](/oferta/uslugi/wykopy-waskoprzestrzenne), także w wąskich miejscach,
            - wykopy pod fundamenty słupów,
            - dowóz fundamentów i słupów, rozładunek [samochodem z HDS](/oferta/transport/samochody-2-osiowe),
            - zasypanie, zagęszczenie i odtworzenie chodnika, kostki lub asfaltu.

            ## Kable, o których łatwo zapomnieć

            Przy budowie drogi lub parkingu warto od razu położyć puste rury osłonowe pod jezdnią, nawet jeśli latarnie mają stanąć później. Kosztuje to niewiele, a po latach kabel da się przeciągnąć bez rozcinania nawierzchni. To samo dotyczy przewodów do kamer, szlabanu czy ładowarki samochodów.

            Trasę kabla dobrze jest też nanieść na mapę. Następna ekipa, która będzie tam kopać, będzie wiedziała, gdzie uważać.

            ## Co przygotować do wyceny

            Oświetlenie robi się według projektu, więc najlepiej zacząć od niego. Podaj też długość odcinka, liczbę słupów i to, czy droga dopiero powstaje, czy już istnieje. Jeżeli planujesz całą ulicę lub parking, zobacz [kompleksowe inwestycje drogowe](/oferta/uslugi/kompleksowe-inwestycje-drogowe).
            """),

        new("Niwelacja terenu",
            "Niwelacja i wyrównanie terenu – Olkusz",
            "Niwelacja działki pod dom, ogród, plac lub drogę. Koparki, wywóz nadmiaru ziemi i dowóz brakującej własnym transportem. Olkusz i okolice.",
            """
            Wyrównujemy działki i place pod budowę domu, hali, drogi, parkingu albo pod ogród. Ziemię przesuwamy na miejscu, a nadmiar wywozimy lub brakującą dowozimy własnymi samochodami.

            ## Na czym polega niwelacja

            Teren doprowadza się do wysokości, której potrzebuje dalsza robota. Czasem ma być płasko, częściej z lekkim spadkiem, żeby woda odpływała od budynku, a nie stała pod ścianą.

            Zaczyna się od [zdjęcia humusu](/oferta/uslugi/zbieranie-humusu). Potem wyższe miejsca się ścina, niższe zasypuje i zagęszcza. Na końcu można rozłożyć humus z powrotem, jeśli ma tam rosnąć trawa.

            ## Jaką maszyną

            - mała działka, ogród, wąski wjazd: [minikoparka z lemieszem](/oferta/wypozyczenie-maszyn/minikoparki),
            - działka pod dom: [koparko-ładowarka](/oferta/wypozyczenie-maszyn/koparko-ladowarki), która kopie, przewozi i rozplantowuje ziemię,
            - duże place i skarpy: [koparki](/oferta/wypozyczenie-maszyn/koparki) z szeroką łyżką skarpową oraz wywrotki lub wozidło.

            Nie musisz wybierać sam. Opisz teren, a dobierzemy maszynę.

            ## Od czego zależy koszt

            Najwięcej zmienia ilość ziemi do przewiezienia. Jeśli to, co ścięte w jednym miejscu, da się wykorzystać w drugim, odpada wywóz i dowóz. Liczą się też różnica wysokości, rodzaj gruntu i dojazd.

            ## Dokąd popłynie woda

            Podniesienie albo obniżenie działki zmienia drogę, którą spływa deszczówka. Nie wolno kierować jej na sąsiednią posesję, a przy ścianie domu też nie ma prawa stać. Dlatego przed robotą ustalamy, gdzie jest najniższy punkt i dokąd ma odpływać woda: do rowu, zbiornika czy po prostu na trawnik. Czasem wystarczy sam spadek, a czasem przyda się [odwodnienie](/oferta/uslugi/wykonywanie-kanalizacji).

            ## Co podać do wyceny

            Powierzchnię działki, przybliżoną różnicę poziomów i to, co ma na niej powstać. Pomogą zdjęcia i informacja, jak szeroka jest brama.
            """),

        new("Korytowanie",
            "Korytowanie pod drogę i kostkę – Olkusz",
            "Korytowanie pod drogę, podjazd, parking i kostkę brukową: wykop na zadaną głębokość, wywóz ziemi, zagęszczenie i podbudowa. Olkusz i okolice.",
            """
            Korytowanie to wybranie gruntu na głębokość, którą zajmie podbudowa i nawierzchnia. Robimy je pod drogi, parkingi, chodniki, podjazdy i place, od razu z wywozem ziemi.

            ## Dlaczego nie warto na tym oszczędzać

            Kostka albo asfalt położone na zbyt płytkim korycie wyglądają dobrze przez pierwszy sezon. Potem przychodzi mróz, grunt pracuje i nawierzchnia zaczyna falować. Głębokość dobiera się do obciążenia i gruntu: inaczej pod chodnik, inaczej pod podjazd, a jeszcze inaczej pod drogę dla ciężarówek.

            ## Jak to robimy

            - zdejmujemy humus i składamy go osobno, jeśli ma się jeszcze przydać,
            - wybieramy grunt do ustalonej głębokości i nadajemy dnu spadek,
            - ładujemy ziemię prosto na [wywrotki](/oferta/transport/samochody-4-osiowe) i wywozimy,
            - zagęszczamy dno, a w razie potrzeby układamy podbudowę z kruszywa.

            Przy krótkich i wąskich odcinkach pracują [minikoparki](/oferta/wypozyczenie-maszyn/minikoparki) i [koparko-ładowarki](/oferta/wypozyczenie-maszyn/koparko-ladowarki), przy drogach i placach większe [koparki](/oferta/wypozyczenie-maszyn/koparki).

            ## Samo korytowanie czy całość

            Możemy wykonać tylko koryto pod Twoją ekipę brukarską. Możemy też dokończyć robotę: [ułożyć kostkę i obrzeża](/oferta/uslugi/ukladanie-kostki-i-obrzezy) albo [nawierzchnię asfaltową](/oferta/uslugi/nawierzchnie-bitumiczne).

            ## Ile ziemi trzeba będzie wywieźć

            Łatwo to policzyć: powierzchnia razy głębokość. Podjazd o powierzchni 100 m² korytowany na 40 cm to 40 m³ gruntu, a po wykopaniu ziemia się spulchnia i zajmuje około jednej czwartej więcej. W praktyce oznacza to cztery albo pięć kursów wywrotki o ładowności 17 ton. Jeśli część ziemi zostaje na działce, na przykład do [wyrównania terenu](/oferta/uslugi/niwelacja-terenu), kursów będzie mniej.

            ## Co podać do wyceny

            Długość, szerokość i głębokość, jeśli jest znana, oraz przeznaczenie nawierzchni. Daj też znać, czy ziemia zostaje na działce, czy mamy ją zabrać.
            """),

        new("Wykopy pod fundamenty",
            "Wykopy pod fundamenty – Olkusz i okolice",
            "Wykopy pod fundamenty domów, hal i budynków gospodarczych. Koparka z operatorem, zdjęcie humusu, wywóz ziemi i zasypanie. Olkusz i okolice.",
            """
            Kopiemy pod fundamenty domów, garaży, hal i budynków gospodarczych. Przyjeżdżamy z koparką i operatorem, a jeśli ziemi jest za dużo, wywozimy ją własnymi samochodami.

            ## Co możemy zrobić przy fundamentach

            - [zdjąć humus](/oferta/uslugi/zbieranie-humusu) i odłożyć go na bok działki,
            - wykopać ławy, stopy albo cały wykop pod płytę lub piwnicę,
            - wywieźć nadmiar ziemi i przywieźć piasek lub kruszywo,
            - zasypać fundamenty i zagęścić zasypkę warstwami,
            - wykopać [rowy pod przyłącza](/oferta/uslugi/wykopy-waskoprzestrzenne): wodę, kanalizację i prąd.

            Większość z tego robi jedna maszyna w czasie jednego przyjazdu, więc warto zaplanować to razem.

            ## Jaka koparka pod dom jednorodzinny

            Na większości działek sprawdza się [koparko-ładowarka](/oferta/wypozyczenie-maszyn/koparko-ladowarki) albo [midikoparka JCB 50Z-2](/oferta/wypozyczenie-maszyn/jcb-50-z2) o masie 5 t, która kopie tuż przy ogrodzeniu lub ścianie. Pod hale i głębokie wykopy przyjeżdżają większe [koparki](/oferta/wypozyczenie-maszyn/koparki). Do ciasnego podwórka zmieści się [minikoparka](/oferta/wypozyczenie-maszyn/minikoparki).

            ## Zanim przyjedziemy

            Budynek powinien być wytyczony przez geodetę, a na działce potrzebne jest miejsce na odkład ziemi. Dno wykopu najlepiej zalać betonem szybko po odkopaniu, bo deszcz rozmiękcza grunt. Dobrze więc umówić termin tak, żeby ekipa od fundamentów weszła zaraz po nas.

            ## Ławy, płyta czy piwnica

            Od rodzaju fundamentu zależy, ile ziemi trzeba wybrać. Pod ławy kopie się wąskie rowy, więc urobku jest najmniej. Pod płytę zdejmuje się grunt z całego obrysu domu, ale płytko, a potem dowozi kruszywo na podbudowę. Piwnica to już [duży wykop](/oferta/uslugi/wykopy-szerokoprzestrzenne) ze skarpami, z którego większość ziemi trzeba wywieźć. Napisz, który wariant masz w projekcie, a dobierzemy koparkę i liczbę samochodów.

            ## Co podać do wyceny

            Wymiary budynku i głębokość posadowienia z projektu, miejscowość oraz to, czy ziemia zostaje na działce. Jeśli wiesz, że w gruncie jest skała, glina albo woda, powiedz o tym od razu.
            """),

        new("Zbieranie humusu",
            "Zdejmowanie humusu – Olkusz i okolice",
            "Zdejmowanie humusu z działki pod dom, drogę lub plac. Odkład na miejscu albo wywóz własnymi wywrotkami. Koparki z operatorem, Olkusz i okolice.",
            """
            Zdejmujemy wierzchnią, żyzną warstwę ziemi przed budową domu, drogi, hali albo placu. Humus odkładamy w pryzmę na działce lub wywozimy.

            ## Dlaczego trzeba go zdjąć

            Humus to ziemia z resztkami roślin i korzeniami. Dobrze w niej rośnie trawa, ale jako podłoże pod budowę się nie nadaje, bo chłonie wodę i z czasem osiada. Pod fundamentem, podjazdem ani drogą nie może zostać.

            Warstwa ma zwykle od kilkunastu do około trzydziestu centymetrów, ale na każdej działce jest inna. Operator widzi po kolorze i strukturze gruntu, gdzie się kończy.

            ## Nie wywoź wszystkiego

            Po budowie humus przyda się pod trawnik, rabaty i do wyrównania działki. Kupowanie go potem drugi raz to niepotrzebny wydatek. Najlepiej odłożyć go osobno, z dala od wykopu, i nie mieszać z gliną i piaskiem z głębszych warstw. Nadmiar zabierzemy [wywrotką](/oferta/transport/samochody-4-osiowe).

            ## Czym pracujemy

            Na działkach pod domy najczęściej [koparko-ładowarką](/oferta/wypozyczenie-maszyn/koparko-ladowarki). Na większych powierzchniach, pod drogi i hale, [koparkami](/oferta/wypozyczenie-maszyn/koparki) z szeroką łyżką i kilkoma samochodami w obiegu. Jeśli ziemia jest pełna kamieni, można ją oczyścić [przesiewaczem](/oferta/wypozyczenie-maszyn/przesiewacze) na miejscu.

            ## Kiedy zdejmować i jak przechowywać

            Najlepiej, gdy jest sucho. Mokry humus klei się do łyżki, miesza z gliną, a ciężkie maszyny robią w nim koleiny. Pryzmę warto usypać z boku, w miejscu, którego nie trzeba będzie odkopywać w trakcie budowy, i nie jeździć po niej, żeby ziemia się nie ubiła.

            Ile tego będzie? Z 500 m² przy warstwie 20 cm wychodzi 100 m³, więc miejsce na pryzmę trzeba zaplanować od razu.

            ## Następny krok

            Po zdjęciu humusu od razu możemy zrobić [niwelację](/oferta/uslugi/niwelacja-terenu), [wykopy pod fundamenty](/oferta/uslugi/wykopy-pod-fundamenty) albo [korytowanie](/oferta/uslugi/korytowanie). Do wyceny podaj powierzchnię, miejscowość i to, czy ziemia zostaje, czy jedzie na wywóz.
            """),

        new("Rekultywacja",
            "Rekultywacja terenu – Olkusz i okolice",
            "Rekultywacja terenu po budowie i robotach ziemnych: uprzątnięcie, wyrównanie, rozłożenie humusu i przygotowanie pod zieleń. Olkusz i okolice.",
            """
            Doprowadzamy teren do porządku po budowie i robotach ziemnych. Po ciężkim sprzęcie zostają koleiny, pryzmy ziemi i ubity grunt, na którym nic nie chce rosnąć.

            ## Co obejmuje robota

            - zebranie i wywóz resztek ziemi, gruzu i kruszywa,
            - zasypanie dołów i wyrównanie kolein,
            - uformowanie skarp i rowów, żeby woda miała gdzie spływać,
            - rozluźnienie ubitego gruntu,
            - rozłożenie humusu i wyrównanie go pod obsianie.

            Zakres dopasowujemy do miejsca. Czasem wystarczy jeden dzień z [koparko-ładowarką](/oferta/wypozyczenie-maszyn/koparko-ladowarki), a czasem trzeba przewieźć kilkadziesiąt samochodów ziemi.

            ## Humus z budowy

            Najtaniej wychodzi, gdy na początku budowy ktoś pomyślał o końcu i odłożył [humus zdjęty z działki](/oferta/uslugi/zbieranie-humusu). Jeśli leży w pryzmie i jest pełen kamieni, przesiejemy go na miejscu [przesiewaczem Tesab](/oferta/wypozyczenie-maszyn/tesab-ts1340) i rozłożymy z powrotem. Gdy go brakuje, dowieziemy ziemię własnym transportem.

            ## Skarpy i rowy

            Do profilowania skarp i czyszczenia rowów mamy koparki z głowicą uchylno-obrotową i szerokimi łyżkami, między innymi [Atlas 175W](/oferta/wypozyczenie-maszyn/atlas-175-wsr) z długim wysięgnikiem. Może stać na drodze i sięgać dalej, bez rozjeżdżania tego, co już zostało wyrównane.

            ## Kiedy najlepiej to zrobić

            Trawę sieje się wiosną albo pod koniec lata, dlatego ziemię dobrze rozłożyć tuż przed tym terminem. Humus zostawiony goły na zimę spłukuje deszcz, a latem zarasta chwastami. Roboty zaczynamy, gdy grunt obeschnie, bo na mokrym ciężka maszyna zostawi nowe koleiny zamiast wyrównać stare. Jeśli budowa kończy się jesienią, można wcześniej wywieźć resztki i wyrównać teren, a humus rozłożyć na wiosnę.

            ## Co podać do wyceny

            Powierzchnię, stan terenu i to, jak ma wyglądać na koniec: trawnik, łąka, pobocze czy plac. Zdjęcia bardzo ułatwiają sprawę.
            """),

        new("Wykopy wąskoprzestrzenne",
            "Wykopy pod kable, wodę i kanalizację – Olkusz",
            "Wykopy wąskoprzestrzenne pod wodociąg, kanalizację, gaz i kable. Minikoparki do ciasnych miejsc, zasypanie i odtworzenie nawierzchni. Olkusz.",
            """
            Kopiemy rowy pod wodociąg, kanalizację, gaz, kable i drenaż. Mamy minikoparki, które wjadą przez furtkę, i koparki kołowe do długich odcinków przy drogach.

            ## Co to jest wykop wąskoprzestrzenny

            Tak nazywa się wykop o szerokości dna do 1,5 metra, znacznie dłuższy niż szerszy, czyli typowy rów pod rurę lub kabel. Im węższy, tym mniej ziemi do wybrania, zasypania i zagęszczenia. Szerszy to już [wykop szerokoprzestrzenny](/oferta/uslugi/wykopy-szerokoprzestrzenne).

            ## Maszyna dobrana do miejsca

            - [Minikoparki JCB](/oferta/wypozyczenie-maszyn/minikoparki) o masie 1,7 i 1,9 t: ogrody, podwórka, przejścia między budynkami. Mają rozsuwane podwozie i gumowe gąsienice, które oszczędzają kostkę i trawnik.
            - [Midikoparka JCB 50Z-2](/oferta/wypozyczenie-maszyn/jcb-50-z2): praca tuż przy ścianie, ogrodzeniu lub jezdni.
            - [Koparko-ładowarki](/oferta/wypozyczenie-maszyn/koparko-ladowarki): przyłącza na działce, z łyżką 30 lub 60 cm.
            - [Koparki kołowe](/oferta/wypozyczenie-maszyn/koparki): wodociągi i kanalizacja wzdłuż dróg.

            ## Bezpieczeństwo i zasypka

            Zanim zaczniemy, trzeba wiedzieć, co już leży w ziemi, dlatego prosimy o mapę z uzbrojeniem terenu. Ścian głębszego wykopu nie zostawia się bez zabezpieczenia: albo się je umacnia, albo robi skarpy.

            Zasypujemy warstwami i każdą zagęszczamy. Wykop zasypany naraz prędzej czy później się zapadnie, a wraz z nim chodnik lub droga. Jeśli rów przecina nawierzchnię, możemy odtworzyć [kostkę](/oferta/uslugi/ukladanie-kostki-i-obrzezy) albo [asfalt](/oferta/uslugi/nawierzchnie-bitumiczne).

            ## Jak głęboko się kopie

            To zależy od tego, co ma leżeć w ziemi. Rura z wodą musi być poniżej głębokości przemarzania, czyli w naszym rejonie około metra i więcej. Głębokość kanalizacji wynika ze spadku, więc na końcu długiego odcinka bywa znacznie większa niż na początku. Kable układa się płycej, w piasku i pod folią ostrzegawczą. Dokładne wartości podaje projekt i to jego się trzymamy.

            ## Co podać do wyceny

            Długość i głębokość wykopu, przeznaczenie oraz szerokość najwęższego miejsca na trasie. Rury układasz sam? Wykopiemy i zasypiemy. Potrzebujesz całości? Zobacz [wykonywanie kanalizacji](/oferta/uslugi/wykonywanie-kanalizacji).
            """),

        new("Wykopy szerokoprzestrzenne",
            "Wykopy szerokoprzestrzenne – Olkusz i okolice",
            "Duże wykopy pod hale, zbiorniki, piwnice i drogi. Koparki do 35 ton, wywóz ziemi własnymi samochodami, przesiewanie urobku. Olkusz, Małopolska, Śląsk.",
            """
            Wykonujemy duże wykopy pod hale, piwnice, zbiorniki, obiekty inżynieryjne i drogi. Kopiemy i od razu wywozimy, bo mamy własne koparki i własne samochody.

            ## Przy dużym wykopie liczy się rytm

            Koparka, która czeka na samochód, kosztuje tyle samo co ta, która kopie. Dlatego dobieramy liczbę aut do wydajności maszyny i odległości wywozu. Koparką, wywrotkami i kierowcami zarządza jedna firma, więc nie trzeba zgrywać kilku podwykonawców.

            ## Sprzęt

            - [Volvo EC300EL](/oferta/wypozyczenie-maszyn/volvo-ec300el), 35 t: najcięższa koparka w naszym parku, z łyżką 1,4 m. Do dużych ilości ziemi.
            - [Volvo ECR235](/oferta/wypozyczenie-maszyn/volvo-ecr-235), 27 t: krótki tył i głowica uchylno-obrotowa. Do pracy przy budynkach i na skarpach.
            - [Samochody 4-osiowe](/oferta/transport/samochody-4-osiowe) i [ciągniki siodłowe](/oferta/transport/ciagniki-siodlowe) do wywozu.
            - [Wozidło Mecalac](/oferta/wypozyczenie-maszyn/mecalac-revotruck), ładowność 9 t: do przewożenia ziemi po budowie, tam gdzie ciężarówka ugrzęźnie.

            ## Urobek nie zawsze musi wyjechać

            Część ziemi zwykle da się wykorzystać do zasypek, [niwelacji](/oferta/uslugi/niwelacja-terenu) albo [nasypów](/oferta/uslugi/nasypy). Jeśli jest w niej dużo kamieni, można ją rozdzielić na frakcje [przesiewaczem](/oferta/wypozyczenie-maszyn/tesab-ts1340) na placu. Każdy kurs mniej to oszczędność.

            ## Skarpy i woda w wykopie

            Ściany dużego wykopu robi się pochyłe. Im luźniejszy grunt, tym łagodniejsza skarpa, więc u góry wykop jest zawsze wyraźnie szerszy niż na dnie. Trzeba to uwzględnić, gdy obok stoi budynek albo biegnie ogrodzenie. Ziemi i ciężkich samochodów nie stawia się przy samej krawędzi.

            Drugi temat to woda. Po ulewie dno rozmięka i traci nośność, dlatego ostatnią warstwę najlepiej wybrać tuż przed następnym etapem robót.

            ## Co podać do wyceny

            Wymiary i głębokość wykopu albo projekt, rodzaj gruntu, jeśli są badania, oraz dojazd dla ciężkiego sprzętu. Daj też znać, czy masz miejsce na odkład. Pod dom jednorodzinny zobacz osobno [wykopy pod fundamenty](/oferta/uslugi/wykopy-pod-fundamenty).
            """),

        new("Nasypy",
            "Nasypy drogowe i budowlane – Olkusz",
            "Budowa nasypów pod drogi, place i budynki. Dowóz gruntu i kruszywa, układanie warstwami, zagęszczanie i profilowanie skarp. Olkusz, Małopolska, Śląsk.",
            """
            Budujemy nasypy pod drogi, dojazdy, place i budynki. Dowozimy grunt, układamy go warstwami, zagęszczamy i profilujemy skarpy.

            ## Nasyp robi się warstwami

            Ziemia wysypana na jedną kupę i przejechana z góry wygląda solidnie, ale zagęszczona jest tylko na wierzchu. Reszta osiada latami, razem z drogą. Dlatego materiał rozkłada się cienko i zagęszcza każdą warstwę przed następną.

            Ważne jest też to, co pod spodem. Przed usypaniem trzeba [zdjąć humus](/oferta/uslugi/zbieranie-humusu), a na pochyłym terenie wyciąć stopnie, żeby nasyp nie zsunął się po zboczu.

            ## Z czego

            Nie każdy grunt się nadaje. Glina nasiąknięta wodą, humus i ziemia z korzeniami odpadają. Dobrze sprawdza się piasek, pospółka i kruszywo, a często także przesiany urobek z [wykopu](/oferta/uslugi/wykopy-szerokoprzestrzenne) na tej samej budowie. Wtedy oszczędza się na transporcie w obie strony.

            ## Czym pracujemy

            - [wywrotki 4-osiowe](/oferta/transport/samochody-4-osiowe) i [ciągniki siodłowe](/oferta/transport/ciagniki-siodlowe) do dowozu,
            - [koparki](/oferta/wypozyczenie-maszyn/koparki) do rozkładania i profilowania skarp,
            - [walce](/oferta/wypozyczenie-maszyn/walce) i [zagęszczarki](/oferta/wypozyczenie-maszyn/zageszczarki) dobrane do szerokości i grubości warstwy.

            Skarpy po uformowaniu można pokryć humusem i obsiać. Trawa trzyma ziemię i chroni przed spływaniem w czasie deszczu.

            ## Nie tylko duże drogi

            Nasyp bywa potrzebny także przy domu: gdy działka leży niżej niż droga, podjazd jest za stromy albo teren trzeba podnieść przed budową. Zasada jest ta sama co przy drodze, zmienia się tylko skala i maszyna. Na małej działce wystarczy [koparko-ładowarka](/oferta/wypozyczenie-maszyn/koparko-ladowarki) i zagęszczarka. Przy podnoszeniu terenu trzeba też pamiętać o wodzie: nie może spływać na posesję sąsiada.

            ## Co podać do wyceny

            Długość, szerokość i wysokość nasypu, przeznaczenie i dojazd. Jeżeli masz grunt na miejscu, opisz go albo przyślij zdjęcie. Nasyp jest częścią większej drogi? Zobacz [kompleksowe inwestycje drogowe](/oferta/uslugi/kompleksowe-inwestycje-drogowe).
            """)
    ];

    internal static readonly Page[] Transport =
    [
        new("Samochody 4-osiowe",
            "Wywrotki: kruszywo, piasek, ziemia – Olkusz",
            "Wywrotki 4-osiowe o ładowności 17 ton. Transport kruszywa, piasku, ziemi i gruzu na budowę i z budowy. Własne auta i kierowcy, Olkusz i okolice.",
            """
            Wozimy kruszywo, piasek, ziemię i gruz czteroosiowymi wywrotkami o ładowności 17 ton. Obsługujemy budowy domów, dróg i place w Olkuszu, okolicy i sąsiednich województwach.

            ## Kiedy czteroosiówka jest najlepsza

            Cztery osie rozkładają ciężar, więc auto radzi sobie na nieutwardzonym placu lepiej niż zestaw z naczepą i potrzebuje mniej miejsca do zawrócenia. To dobry wybór na większość budów domów i na wywóz ziemi z wykopu.

            Dla orientacji: 17 ton to około 10 metrów sześciennych piasku. Dokładna ilość zależy od materiału i jego wilgotności, bo mokry waży wyraźnie więcej.

            ## Co przewozimy

            - piasek, pospółkę i kruszywo na podbudowy,
            - ziemię z wykopów i [humus](/oferta/uslugi/zbieranie-humusu),
            - gruz i destrukt asfaltowy po [frezowaniu](/oferta/uslugi/frezowanie-nawierzchni).

            ## Załadunek też po naszej stronie

            Jeśli na placu nie ma czym ładować, przyjedziemy z [koparko-ładowarką](/oferta/wypozyczenie-maszyn/koparko-ladowarki) albo [koparką](/oferta/wypozyczenie-maszyn/koparki) i operatorem. Zajmiemy się również całą robotą, na przykład [wykopami pod fundamenty](/oferta/uslugi/wykopy-pod-fundamenty) z wywozem ziemi.

            ## Ile kursów potrzeba

            Przykład: podbudowa o grubości 30 cm na powierzchni 100 m² to 30 m³ zagęszczonego kruszywa. Waży około 55–60 ton, czyli trzeba czterech kursów. Przy ziemi z wykopu liczy się podobnie, tylko trzeba pamiętać, że po wykopaniu zajmuje więcej miejsca niż w gruncie. Nie musisz tego liczyć sam. Podaj wymiary i grubość warstwy, a policzymy kursy za Ciebie.

            ## Zanim zamówisz

            Sprawdź, czy ciężkie auto dojedzie: szerokość bramy, zakręty, ograniczenia tonażu na drodze i przewody nad wjazdem. Podniesiona skrzynia potrzebuje sporo miejsca nad sobą. Do wyceny podaj, co wieziemy, ile, skąd i dokąd. Przy bardzo dużych ilościach taniej może wyjść [ciągnik siodłowy](/oferta/transport/ciagniki-siodlowe).
            """),

        new("Ciągniki siodłowe",
            "Transport kruszyw i ziemi do 26 ton – Olkusz",
            "Transport kruszyw, piasku i ziemi ciągnikami siodłowymi, 26 ton w jednym kursie. Na duże budowy i dłuższe trasy. Olkusz, Małopolska, Śląsk.",
            """
            Przy dużych ilościach materiału wozimy ciągnikami siodłowymi z naczepą, po 26 ton w jednym kursie. Mniej kursów oznacza niższy koszt tony i mniejszy ruch na budowie.

            ## Kiedy zestaw się opłaca

            W jednym kursie jedzie o połowę więcej niż [wywrotką czteroosiową](/oferta/transport/samochody-4-osiowe). Im dłuższa trasa i większa ilość, tym bardziej to widać. Dlatego zestawy wysyłamy na budowy dróg, place, hale i wszędzie tam, gdzie potrzeba setek ton kruszywa.

            ## Kiedy lepsza będzie wywrotka

            Ciągnik z naczepą jest długi. Potrzebuje utwardzonego dojazdu, szerokiej bramy i miejsca, żeby zawrócić. Na świeżo rozkopaną działkę albo w wąską osiedlową uliczkę lepiej wysłać auto czteroosiowe. Nie musisz tego rozstrzygać sam, wystarczy, że opiszesz dojazd.

            ## Co wozimy

            - kruszywa i tłuczeń na podbudowy,
            - piasek i pospółkę,
            - ziemię z [dużych wykopów](/oferta/uslugi/wykopy-szerokoprzestrzenne) i na [nasypy](/oferta/uslugi/nasypy).

            ## Stałe dostawy na budowę

            Przy większych robotach ważniejsza od jednego kursu jest regularność. Ustalamy, ile ton dziennie potrzebuje budowa, i do tego dobieramy liczbę samochodów. Flota jest nasza, więc nie czekamy na wolny termin u przewoźnika.

            ## Jak przygotować plac na dostawę

            - twardy, równy grunt, na którym długi zestaw nie ugrzęźnie,
            - miejsce do zawrócenia albo osobny wyjazd,
            - osobna pryzma na każdy rodzaj kruszywa, żeby frakcje się nie mieszały,
            - odstęp od krawędzi wykopu i od przewodów nad placem.

            Dobrze, jeśli na miejscu jest maszyna, która odsunie materiał przed kolejnym kursem. Możemy przysłać własną [koparko-ładowarkę](/oferta/wypozyczenie-maszyn/koparko-ladowarki) z operatorem.

            ## Co podać do wyceny

            Rodzaj materiału, łączną ilość, miejsce załadunku i rozładunku oraz tempo, w jakim ma przyjeżdżać.
            """),

        new("Naczepa niskopodwoziowa",
            "Transport niskopodwoziowy maszyn – Olkusz",
            "Transport maszyn budowlanych naczepą niskopodwoziową do 25 ton: koparki, walce, rozkładarki, frezarki. Własny zestaw, Olkusz, Małopolska, Śląsk.",
            """
            Przewozimy maszyny budowlane i inne ciężkie, wysokie ładunki naczepą niskopodwoziową o ładowności 25 ton. Na co dzień wozimy nią własny sprzęt, więc wiemy, jak go załadować i zabezpieczyć.

            ## Po co niska platforma

            Koparka czy rozkładarka ustawiona na zwykłej naczepie byłaby za wysoka, żeby bezpiecznie przejechać pod wiaduktem. Niskie podwozie zostawia zapas wysokości, a niżej położony środek ciężkości poprawia stabilność na zakrętach. Maszyna wjeżdża na naczepę po najazdach.

            ## Co przewozimy

            - koparki gąsienicowe i kołowe do 25 ton,
            - walce, rozkładarki asfaltu i frezarki drogowe,
            - przesiewacze, ładowarki i wozidła,
            - inne ciężkie ładunki, na przykład elementy konstrukcji i zbiorniki.

            Do mniejszych maszyn, do 13 ton, wystarczy [laweta 3-osiowa](/oferta/transport/laweta-3-osiowa).

            ## Co musimy wiedzieć

            Podaj markę i model maszyny albo jej masę, długość, szerokość i wysokość z osprzętem. Ładunek szerszy lub cięższy, niż pozwalają przepisy, wymaga zezwolenia, a to wpływa na termin. Powiedz też, czy maszyna jest sprawna i wjedzie o własnych siłach.

            Ważne jest również miejsce rozładunku: zestaw jest długi i potrzebuje twardego, równego podłoża.

            ## Jak przygotować maszynę do przewozu

            - oczyść gąsienice lub koła z błota, bo gubione na drodze jest niebezpieczne,
            - przygotuj osobno łyżki i osprzęt, który nie jest zamontowany,
            - sprawdź, czy nic nie cieknie i czy hamulec postojowy trzyma,
            - zostaw kluczyki i dokumenty maszyny na miejscu,
            - zapewnij dojazd i miejsce na rozłożenie najazdów.

            Dzięki temu załadunek idzie sprawnie, a zestaw nie blokuje drogi ani wjazdu na budowę.

            ## Maszyna razem z transportem

            Jeśli dopiero szukasz sprzętu, zajrzyj do [wypożyczalni maszyn](/oferta/wypozyczenie-maszyn). Wynajmujemy koparki, walce i rozkładarki z operatorem i sami dowozimy je na budowę.
            """),

        new("Laweta 3-osiowa",
            "Laweta do maszyn budowlanych – Olkusz",
            "Laweta 3-osiowa do 13 ton: przewóz minikoparek, koparko-ładowarek, walców i innych maszyn. Olkusz i okolice, Małopolska, Śląsk. Wycena bezpłatna.",
            """
            Lawetą 3-osiową przewozimy maszyny i urządzenia do 13 ton. Jest krótsza i zwrotniejsza niż [zestaw niskopodwoziowy](/oferta/transport/naczepa-niskopodwoziowa), dlatego sprawdza się przy mniejszym sprzęcie i ciaśniejszych dojazdach.

            ## Co się na niej zmieści

            - minikoparki i midikoparki,
            - koparko-ładowarki, na przykład JCB 3CX i 4CX,
            - małe walce, zagęszczarki i miniładowarki,
            - ciągniki i maszyny rolnicze,
            - inne urządzenia, które trudno przewieźć zwykłym autem.

            Koparko-ładowarka może wprawdzie jechać po drodze sama, ale powoli. Na dalszą trasę laweta jest szybsza i nie zużywa opon ani motogodzin.

            ## Przewóz Twojej maszyny

            Wozimy nie tylko sprzęt z naszej wypożyczalni. Przewieziemy maszynę między budowami, do serwisu albo po zakupie. Powiedz od razu, czy jest na chodzie, bo niesprawną trzeba wciągnąć lub załadować inaczej.

            ## Co podać do wyceny

            Markę, model i masę maszyny, miejsce odbioru i dostawy oraz termin. Przy nietypowym sprzęcie dołącz wymiary i zdjęcie.

            ## Laweta czy naczepa niskopodwoziowa

            Decyduje masa i wysokość. Dla orientacji: nasze minikoparki ważą niecałe 2 tony, midikoparka 5 ton, a koparko-ładowarki 8–9 ton, więc wszystkie jadą lawetą. Koparka kołowa waży już 17 ton i potrzebuje niskiej naczepy. Jeśli maszyna jest lekka, ale wysoka, też lepiej wziąć niższy zestaw. Nie znasz masy? Znajdziesz ją na tabliczce znamionowej, a często wystarczy nam sam model.

            ## A może wynajem

            Jeśli przewozisz maszynę tylko na kilka dni pracy, porównaj koszt z wynajmem na miejscu. [Minikoparka](/oferta/wypozyczenie-maszyn/minikoparki) lub [koparko-ładowarka](/oferta/wypozyczenie-maszyn/koparko-ladowarki) z operatorem przyjedzie prosto na budowę.
            """),

        new("Samochody 2-osiowe",
            "Samochód z HDS: przywóz i rozładunek – Olkusz",
            "Dwuosiowy samochód z żurawiem HDS: przewóz i rozładunek palet, kręgów, krawężników, stali i materiałów budowlanych. Olkusz i okolice.",
            """
            Dwuosiowy samochód z żurawiem HDS przywozi materiał i sam go rozładowuje. Na budowie nie trzeba mieć wózka widłowego ani zbierać ludzi do noszenia.

            ## Co przywozimy i rozładowujemy

            - palety z kostką, bloczkami, cegłą i dachówką,
            - kręgi, studnie i przepusty betonowe,
            - krawężniki i obrzeża,
            - zbrojenie, profile stalowe i szalunki,
            - drewno i elementy konstrukcji.

            Materiał możemy odebrać z hurtowni albo składu, który wskażesz.

            ## Dwie osie to łatwiejszy dojazd

            Auto jest krótsze od czteroosiowej wywrotki i zestawu z naczepą, więc wjedzie na osiedlową uliczkę i zawróci na niewielkim placu. Ładunek może trafić za ogrodzenie albo na drugą stronę wykopu, czyli tam, gdzie i tak trzeba by go nosić ręcznie.

            ## O co zapytamy

            Ile waży najcięższy element i jak daleko od samochodu ma stanąć. Żuraw podnosi najwięcej tuż przy aucie, a im dalej sięga, tym mniej udźwignie. Zapytamy też o miejsce na rozłożenie podpór i o linie energetyczne w pobliżu.

            ## Jak przygotować miejsce rozładunku

            - twardy grunt, bo podpory żurawia mocno naciskają na podłoże,
            - wolna przestrzeń nad samochodem: bez gałęzi i przewodów,
            - wyznaczone miejsce na materiał, żeby nie przestawiać go drugi raz,
            - nikt nie stoi pod ładunkiem ani na jego drodze.

            Jeśli podłoże jest miękkie albo dojazd wąski, uprzedź nas przez telefon. Ustalimy wtedy, gdzie najlepiej ustawić auto.

            ## Większy ciężar lub wysokość

            Jeśli ładunek trzeba podać na strop lub dach, lepsza będzie obrotowa ładowarka [Manitou MRT 2260](/oferta/wypozyczenie-maszyn/manitou-mrt-2260) z udźwigiem do 6 t i wysokością podnoszenia do 21 m. Więcej o podnoszeniu i pracy żurawiem piszemy na stronie [usługi HDS](/oferta/transport/transport-hds).
            """)
    ];
}
