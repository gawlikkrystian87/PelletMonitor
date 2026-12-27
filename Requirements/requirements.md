# Pellet Monitor

## Specyfikacja projektu -- stan na 23.12.2026

**Status:** Dokument roboczy -- doprecyzowana specyfikacja fazy 1\
**Wersja dokumentu:** 0.6\
**Platformy docelowe:** Windows Desktop, Android\
**Język aplikacji:** polski (język podstawowy); MVP obsługuje polski i angielski

------------------------------------------------------------------------

## 1. Cel i zakres projektu

Pellet Monitor to aplikacja do monitorowania zużycia peletu, zarządzania
sezonami grzewczymi, ewidencjonowania zakupów oraz analizowania kosztów
ogrzewania.

Podstawowym sposobem pozyskiwania danych o zużyciu jest rejestrowanie
kolejnych uzupełnień zasobnika do pełna. Na podstawie ilości dodanego
peletu i czasu pomiędzy wpisami aplikacja wyznacza szacowane zużycie.

Projekt obejmuje cztery fazy rozwoju. Fazy 1--3 zakładają lokalne
przechowywanie danych. Faza 4 rozszerza rozwiązanie o backend i
synchronizację danych pomiędzy urządzeniami.

### 1.1. Główne cele

-   rejestrowanie uzupełnień zasobnika i zarządzanie sezonami;
-   obliczanie zużycia peletu oraz średniego zużycia dziennego;
-   prezentowanie historii i statystyk;
-   ewidencjonowanie zakupów oraz stanu zapasu;
-   szacowanie kosztów zużycia;
-   analizowanie wpływu warunków pogodowych na zużycie;
-   udostępnienie danych na Windows i Androidzie;
-   docelowa synchronizacja danych pomiędzy urządzeniami.

### 1.2. Podział na fazy

  -----------------------------------------------------------------------
  Faza                                Zakres
  ----------------------------------- -----------------------------------
  **Faza 1 -- Uzupełnianie peletu**   Sezony grzewcze, wpisy uzupełnień,
                                      obliczanie zużycia, historia,
                                      dashboard, statystyki, lokalna baza
                                        danych. Ręczny backup/restore jest
                                        odłożony poza MVP fazy 1.

  **Faza 2 -- Zakup peletu**          Historia zakupów, początkowy zapas,
                                      stan magazynowy, średnia ważona i
                                      koszty zużycia.

  **Faza 3 -- Pogoda**                Integracja z usługą pogodową,
                                      historia temperatur i analiza
                                      zależności pogody oraz zużycia.

  **Faza 4 -- Chmura i                Backend API, baza danych w chmurze,
  synchronizacja**                    konta użytkowników i synchronizacja
                                      pomiędzy Windows i Androidem.
  -----------------------------------------------------------------------

Funkcjonalności faz późniejszych nie są wymagane do uruchomienia faz
wcześniejszych. Wspólna architektura powinna jednak umożliwiać ich
dodanie bez przepisywania podstawowej logiki domenowej.

------------------------------------------------------------------------

## 2. Platformy i założenia ogólne

### 2.1. Platformy docelowe

-   Windows Desktop;
-   Android.

Logika biznesowa powinna być współdzielona pomiędzy platformami.
Interfejs może uwzględniać różnice wynikające z rozmiaru ekranu i
sposobu obsługi urządzenia.

### 2.2. Jednostki i waluta

-   Podstawową jednostką ilości peletu jest kilogram (kg).
-   Walutą aplikacji jest PLN.
-   Ilości i koszty są obliczane z pełną dostępną precyzją.
-   Zaokrąglenia są stosowane na etapie prezentacji wyników.
-   Docelowa dokładność prezentacji zużycia, średnich i kosztów: dwa
    miejsca po przecinku.
-   Szczegółowa polityka prezentacji cen jednostkowych pozostaje do
    ustalenia.

### 2.3. Zasada przechowywania danych

W fazach 1--3: - dane są przechowywane lokalnie w bazie SQLite; - każde
urządzenie posiada własną, niezależną bazę; - aplikacja nie wymaga konta
użytkownika; - dane nie są automatycznie przesyłane do chmury; -
aplikacja powinna działać bez połączenia z internetem, z wyjątkiem
funkcji fazy 3 wymagających pobrania danych pogodowych.

Faza 4: - wprowadzona zostanie baza danych w chmurze; - aplikacja będzie
komunikować się z backendem przez API; - dane będą synchronizowane
pomiędzy urządzeniami; - szczegóły kont, uwierzytelniania, konfliktów i
pracy offline zostaną doprecyzowane przed realizacją tej fazy.

------------------------------------------------------------------------

## 3. Faza 1 -- Uzupełnianie peletu

### 3.1. Zasobnik

-   W fazie 1 interfejs obsługuje jeden zasobnik.
-   Model domenowy i relacje danych od początku uwzględniają możliwość
    obsługi wielu zasobników.
-   Encja `Hopper` jest częścią modelu od fazy 1.
-   Sezony i wpisy uzupełnień są powiązane z zasobnikiem.

Pojemność zasobnika jest konfigurowana w kilogramach i ma charakter
informacyjny. Nie służy do walidowania ilości dodanego peletu ani do
obliczania zużycia. Przekroczenie zadeklarowanej pojemności nie blokuje
zapisu. Może służyć jako górna granica prezentowanego szacunku bieżącego
stanu zasobnika.

### 3.2. Sezony grzewcze

Sezony są definiowane ręcznie przez użytkownika. Sezon reprezentuje
okres, dla którego rozliczane jest zużycie peletu.

Sezon zawiera co najmniej: - identyfikator; - nazwę; - datę
rozpoczęcia wynikającą z wpisu `SeasonStart`; - datę zakończenia
wynikającą z wpisu `SeasonEnd`; - powiązane wpisy uzupełnień; -
powiązanie z zasobnikiem.

Po zamknięciu ostatniego sezonu może nie być aktywnego sezonu. `SeasonStart`
może oznaczać pełny zasobnik albo zawierać początkową ilość peletu w
kilogramach. Stan początkowy jest punktem odniesienia do obliczeń,
szczególnie do pierwszego okresu zużycia. `SeasonEnd` oznacza pełny
zasobnik po uzupełnieniu.

#### Typy wpisów

  -----------------------------------------------------------------------
  Typ                                 Znaczenie
  ----------------------------------- -----------------------------------
  `SeasonStart`                       Rozpoczęcie sezonu. Zapisuje
                                      stan pełny albo początkową ilość
                                      peletu w kg.

  `Regular`                           Standardowe uzupełnienie zasobnika
                                      do pełna.

  `SeasonEnd`                         Zamknięcie sezonu -- zasobnik
                                      zostaje uzupełniony do pełna.
  -----------------------------------------------------------------------

Każdy sezon musi zawierać dokładnie jeden wpis `SeasonStart`. Aktywny
sezon nie ma jeszcze wpisu `SeasonEnd`; zamknięty sezon musi zawierać
dokładnie jeden taki wpis.

#### Reguły chronologii

1.  Sezon rozpoczyna się wpisem `SeasonStart`.
2.  Wpisy `Regular` muszą następować po `SeasonStart` i, jeśli sezon
    jest zamknięty, poprzedzać `SeasonEnd`.
3.  Sezon zostaje zamknięty wpisem `SeasonEnd`.
4.  Nie można rozpocząć kolejnego sezonu, dopóki poprzedni nie zostanie
    zamknięty.
5.  Aplikacja blokuje operacje naruszające chronologię.
6.  Możliwe jest dodawanie wpisów `Regular` z datą wsteczną, ale tylko
    wewnątrz zakresu dat istniejącego sezonu.
7.  Możliwa jest edycja dat istniejących wpisów, jeśli po zmianie
    chronologia pozostaje poprawna.
8.  Nie można zapisać wpisu z datą przyszłą.
9.  Nie mogą istnieć dwa wpisy tego samego dnia.
10. Wszystkie daty są przechowywane jako daty bez godziny.
11. Kolejny sezon może zostać utworzony przez jeden wpis `SeasonStart`,
    który jednocześnie tworzy nowy sezon i musi być późniejszy niż
    `SeasonEnd` poprzedniego sezonu.

#### Edycja i usuwanie

-   `SeasonStart` nie może być usuwany. Dodany `SeasonEnd` również nie
    może być usuwany; można edytować daty tych wpisów.
-   Wpisy `Regular` można edytować i usuwać, również w zamkniętym
    sezonie.
-   Edycja daty `Regular` może przenieść wpis tylko w granicach
    tego samego sezonu.
-   Edycja `SeasonStart` jest dopuszczalna tylko wtedy, gdy nowa data
    jest wcześniejsza niż pierwszy `Regular` i `SeasonEnd` tego sezonu,
    późniejsza niż `SeasonEnd` poprzedniego sezonu oraz wcześniejsza
    niż `SeasonStart` kolejnego sezonu.
-   Ilość początkowa przy `SeasonStart` może być edytowana.
-   Edycja `SeasonEnd` może zmienić wyłącznie datę; ilość peletu
    można zmienić przez podanie dodatniej liczby worków i dodatniej
    wagi jednego worka w kg; ilość jest ponownie obliczana jako ich
    iloczyn.
-   Nowa data `SeasonEnd` musi być późniejsza niż ostatni wpis `Regular`
    w sezonie i wcześniejsza niż `SeasonStart` kolejnego sezonu.
-   Kliknięcie wiersza `SeasonStart`, `Regular` lub `SeasonEnd` na
    ekranie historii, gdzie typ wpisu jest widoczny przy jego dacie,
    otwiera edytor właściwy dla typu wpisu. Dla `SeasonStart` edytowalne
    są data i stan początkowy (pełny zasobnik albo początkowa ilość kg);
    dla `SeasonEnd` edytowalne są data, liczba worków i waga worka.
    Wpisu `SeasonStart` ani `SeasonEnd` nie można usunąć.
-   `SeasonEnd` można zmienić na `Regular` tylko wtedy, gdy w żadnym
    sezonie danego zasobnika nie ma innego wpisu z datą późniejszą niż
    data tego wpisu. Konwersja zachowuje datę, liczbę worków i wagę
    worka, usuwa datę zakończenia sezonu i ponownie otwiera sezon.
-   Edytory wpisów granicznych udostępniają zapis i anulowanie. Błędna
    data, niedodatnia liczba worków lub waga, przekroczenie zakresu
    ilości albo naruszenie chronologii blokuje zapis i pokazuje
    przyczynę; odrzucona zmiana nie modyfikuje danych.
-   Zmiana lub usunięcie wpisu powoduje ponowne obliczenie wszystkich
    zależnych okresów i statystyk. Niepowodzenie przeliczenia blokuje
    zmianę i pokazuje użytkownikowi przyczynę.
-   Usunięcie ostatniego `Regular` nie usuwa `SeasonEnd`; zasób
    zamknięcia nadal rozlicza okres od poprzedniego wpisu.
-   Sezon można usunąć razem z przypisanymi wpisami; operacja wymaga
    potwierdzenia.

### 3.3. Rejestrowanie uzupełnień

Wpis uzupełnienia przechowuje: - datę; - typ wpisu; - liczbę worków; -
wagę jednego worka; - łączną ilość dodanego peletu w kg.

Wzór:

`ilość peletu [kg] = liczba worków × waga worka [kg]`

#### Waga worka

-   Użytkownik określa domyślną wagę worka w ustawieniach.
-   Wartość jest podpowiadana przy dodawaniu wpisu.
-   Można ją zmienić dla pojedynczego wpisu.
-   Każdy wpis przechowuje własną wagę historyczną.
-   Zmiana ustawienia domyślnego nie zmienia wcześniejszych wpisów.

#### Ograniczenia wpisu

-   Liczba worków musi być dodatnią liczbą całkowitą.
-   Waga worka musi być dodatnią liczbą całkowitą w kg.
-   Ilość początkowa przy `SeasonStart` musi być nieujemną liczbą
    całkowitą w kg.
-   W fazie 1 nie przewiduje się ręcznego wpisania łącznej ilości kg
    bez liczby worków i wagi worka.
-   Pojemność zasobnika nie jest ograniczeniem liczby worków ani
    łącznej ilości wpisu.

### 3.4. Obliczanie zużycia

Zużycie w okresie pomiędzy kolejnymi wpisami jest równe ilości peletu
dodanej podczas późniejszego wpisu.

Przykład: - 1 stycznia -- `SeasonStart`, pełny zasobnik; - 10 stycznia
-- dodano 30 kg; - 20 stycznia -- dodano 45 kg.

Wynik: - okres 1--10 stycznia: 30 kg zużycia; - okres 10--20 stycznia:
45 kg zużycia.

`SeasonStart` nie generuje zużycia. `SeasonEnd` rozlicza ostatni okres
sezonu. Zużycie nie jest dzielone proporcjonalnie pomiędzy sezony.

Każda ilość podana podczas późniejszego wpisu `Regular` lub
`SeasonEnd` reprezentuje zużycie przypadające na okres od poprzedniego
wpisu do bieżącego wpisu. Dla `SeasonStart` z podaną ilością
początkową ilość ta jest punktem odniesienia, a nie zakupem ani
zużyciem.

Dla okresu, którego środek daty wchodzi w przyszłość, nie wylicza się
statystyk. Przyszłe wpisy nie są w ogóle dozwolone.

#### Zużycie dzienne

-   Średnie zużycie dzienne jest wyliczane przez równomierne rozłożenie
    ilości zużytej w danym okresie.
-   Jest to estymacja, a nie rzeczywisty pomiar.
-   Dzienne zużycie nie jest zapisywane jako osobny rekord.
-   Statystyki są wyliczane dynamicznie na podstawie wpisów źródłowych.
-   Średnia dzienna aktywnego lub zamkniętego sezonu = łączne zużycie
    / liczba dni od `SeasonStart` do bieżącej daty lub `SeasonEnd`.
-   Gdy sezon trwa mniej niż jeden dzień, średnia dzienna nie jest
    prezentowana.
-   Dla wartości liczbowych wyświetla się najwyżej dwa miejsca po przecinku,
    z pominięciem zbędnych zer dziesiętnych.

### 3.5. Dashboard

Dashboard jest głównym ekranem aplikacji. W fazie 1 prezentuje
informacje dotyczące aktywnego sezonu, w szczególności:
nazwę/identyfikację sezonu, łączne zużycie peletu w kg, średnie dzienne
zużycie w kg/dzień, datę ostatniego uzupełnienia w tym sezonie oraz
szacowany stan zasobnika.

-   Łączne zużycie aktualnego sezonu jest sumą uzupełnień `Regular`
    oraz `SeasonEnd`.
-   Na karcie uzupełnień nazwa sezonu i ostatnia data uzupełnienia
    odpowiadają wybranemu sezonowi; ostatnim uzupełnieniem jest jego
    ostatni wpis `Regular` lub `SeasonEnd`.
-   Dla wybranego zamkniętego sezonu stan zasobnika pokazuje
    „Nie dotyczy”.
-   Szacowany stan zasobnika prezentuje się wyłącznie dla aktywnego
    sezonu. Po uzupełnieniu zasobnik traktowany jest jako pełny, a stan
    szacuje się jako pojemność minus średnie dzienne zużycie aktywnego
    sezonu pomnożone przez pełne dni kalendarzowe od ostatniego
    uzupełnienia. Wynik ogranicza się do zakresu od 0 do pojemności.
-   Gdy aktywny sezon nie dostarcza danych do wyznaczenia średniej,
    zamiast szacunku prezentuje się informację o niewystarczających
    danych. W dniu rozpoczęcia sezonu można pokazać zapisany stan
    początkowy zasobnika.
-   Szacunek nie wpływa na źródłowe obliczenia zużycia. W tej fazie nie
    uwzględnia się temperatury; może ona zostać wykorzystana do
    udoskonalenia szacunku w przyszłości.
-   Po zamknięciu ostatniego sezonu dashboard dopuszcza stan „brak
    aktywnego sezonu”.

Ręczna ewidencja zapasu, ceny i kosztów należą do fazy 2.

### 3.6. Historia uzupełnień

Historia powinna oferować dwa sposoby prezentacji: 1. widok
tabelaryczny; 2. widok osi czasu.

Oba widoki powinny być dostępne na Windows i Androidzie.

Minimalna funkcjonalność pierwszego release'u:

-   tabela i oś czasu;
-   filtr po sezonie;
-   filtr zakresu dat;
-   wyszukiwanie;
-   edycja i usuwanie wpisów `Regular`;
-   domyślne sortowanie od najnowszego wpisu;
-   potwierdzenie przed usunięciem wpisu `Regular`.

### 3.7. Statystyki

Faza 1 obejmuje analizę zużycia na podstawie wpisów: - zużycie w
poszczególnych sezonach; - średnie dzienne zużycie; - zużycie w
wybranych okresach; - porównanie sezonów.

Minimalny zakres pierwszego release'u:

-   zużycie w poszczególnych sezonach;
-   średnie dzienne zużycie;
-   zużycie w wybranym zakresie dat;
-   porównanie sezonów według całkowitego zużycia i średniej dziennej.

Pierwsza wersja może używać tabel i prostych wykresów. Szczegółowe
filtry, nowoczesne wizualizacje i dodatki zakresowe mogą być dodane
później.

### 3.8. Lokalna kopia zapasowa

Ręczny backup i restore nie są częścią MVP fazy 1. Zostały zrealizowane
jako dalsza funkcjonalność fazy 1.

-   Eksport i import są dostępne w Ustawieniach.
-   Kopia jest zapisywana jako JSON z wersją schematu i metadanymi.
-   Import zastępuje całą lokalną bazę danych.
-   Dane kopii są walidowane przed zmianą bazy, a odtworzenie jest
    atomowe.
-   Nieznana lub nieobsługiwana wersja kopii jest odrzucana.
-   Obsługiwana jest wersja schematu 1; przyszłe migracje wymagają
    osobnej decyzji.

------------------------------------------------------------------------

## 4. Faza 2 -- Zakup peletu

Faza 2 rozszerza aplikację o ewidencję zakupów, zapasu i kosztów. Domena
zakupów pozostaje logicznie oddzielona od domeny zużycia i wpisów
uzupełnień.

### 4.1. Historia zakupów

Proponowana encja: `PelletPurchase`.

Zakup przechowuje: - datę; - ilość; - jednostkę zakupu; - wagę worka,
jeśli dotyczy; - cenę całkowitą.

Obsługiwane jednostki: - kilogramy; - worki; - palety.

Standardowa paleta: - 65 worków; - 15 kg na worek; - 975 kg łącznie.

W przypadku zakupu w workach lub na palety ilość jest przeliczana na
kilogramy z użyciem zapisanej w zakupie wagi worka.

Cena jednostkowa zakupu:

`cena za kg = cena całkowita / ilość w kg`

Zakupy można edytować i usuwać. Zmiana danych historycznych powoduje
ponowne przeliczenie zależnego stanu zapasu i kosztów.

### 4.2. Początkowy zapas

Proponowana encja: `InitialStock`.

Użytkownik może wprowadzić stan peletu posiadany przed rozpoczęciem
ewidencji zakupów.

Dane: - data; - ilość peletu w kg; - szacunkowa wartość całkowita; -
wyliczona cena za kg.

Reguły: - w całej ewidencji może istnieć tylko jeden wpis
`InitialStock`; - wpis można edytować i usuwać; - nie jest traktowany
jako rzeczywisty zakup; - nie zwiększa statystyk rzeczywistych
zakupów; - uczestniczy w obliczaniu wartości zapasu i kosztów zużycia.

### 4.3. Wycena zapasu i kosztów

Przyjęta metoda: średnia ważona aktualnego zapasu (moving weighted
average / perpetual weighted average). Nie stosujemy FIFO ani zwykłej
średniej arytmetycznej cen zakupów.

-   Zakup zwiększa ilość i wartość zapasu oraz aktualizuje średnią cenę
    za kg.
-   Zużycie zmniejsza ilość i wartość zapasu.
-   Zużycie jest wyceniane według średniej ceny obowiązującej w danym
    momencie.
-   Obliczenia wykonywane są chronologicznie na podstawie
    `InitialStock`, zakupów i zużycia wynikającego z wpisów uzupełnień.
-   Zmiana wcześniejszego zakupu może wpłynąć na późniejsze koszty
    zużycia; historia musi zostać ponownie przeliczona.

Podstawowa zależność:

`stan zapasu = zapas początkowy + zakupy - zużycie`

Aplikacja prezentuje: - aktualną ilość peletu; - szacunkową wartość
zapasu; - aktualną średnią cenę za kg; - łączną ilość zakupionego
peletu; - łączną ilość zużytego peletu.

### 4.4. Niedobór zapasu i niekompletne koszty

Jeżeli wyliczone zużycie przekracza zarejestrowany zapas: - aplikacja
nie blokuje wpisu zużycia; - nie tworzy automatycznie fikcyjnego
zakupu; - brakująca ilość jest traktowana jako pelet o nieznanym
koszcie; - aplikacja nie przypisuje brakującej ilości szacunkowej ceny.

Jeżeli część zużycia nie ma przypisanej ceny, aplikacja: - prezentuje
znany koszt; - informuje, że dane kosztowe są niekompletne; - pokazuje
ilość zużycia bez przypisanej ceny; - nie szacuje brakującego kosztu.

Po uzupełnieniu historii zakupów koszty są ponownie przeliczane.

### 4.5. Rozszerzenie dashboardu

Faza 2 dodaje do dashboardu: - aktualną ilość peletu; - szacunkową
wartość zapasu; - aktualną średnią cenę za kg; - łączną ilość
zakupionego i zużytego peletu; - szacowany koszt zużycia; - informację o
niekompletnych danych kosztowych.

------------------------------------------------------------------------

## 5. Faza 3 -- Pogoda

Faza 3 dodaje integrację z zewnętrznym źródłem danych pogodowych.

Planowany zakres: - konfiguracja lokalizacji budynku; - pobieranie
danych pogodowych z zewnętrznego API; - przechowywanie historii
temperatur; - pobieranie prognozy pogody; - powiązanie temperatur z
datami okresów zużycia; - analiza zależności pomiędzy temperaturą
zewnętrzną a zużyciem peletu.

Szczegółowy dostawca API, częstotliwość pobierania, zakres danych
pogodowych, zasady przechowywania i prezentacji pozostają do ustalenia.

------------------------------------------------------------------------

## 6. Faza 4 -- Baza danych w chmurze i synchronizacja

Przyjęty kierunek: zewnętrzna baza danych w chmurze, backend API i
synchronizacja danych pomiędzy Windows i Androidem.

Planowany zakres: - backend API; - baza danych w chmurze; - konta i
użytkownicy; - uwierzytelnianie i autoryzacja; - synchronizacja danych
pomiędzy urządzeniami; - obsługa wielu urządzeń; - rozwiązywanie
konfliktów zmian; - obsługa pracy offline i ponownego łączenia; - zdalne
kopie zapasowe; - migracja istniejących danych lokalnych do rozwiązania
synchronizowanego.

W fazach 1--3 nie implementuje się synchronizacji. Architektura powinna
jednak ograniczać zależności logiki biznesowej od lokalnego SQLite, aby
późniejsze dodanie backendu nie wymagało przepisywania domeny i
przypadków użycia.

Dostawca chmury, technologia backendu, protokół synchronizacji i
szczegółowy model bezpieczeństwa pozostają do ustalenia przed realizacją
fazy 4.

------------------------------------------------------------------------

## 7. Architektura rozwiązania

### 7.1. Podejście architektoniczne

Przyjęto **Clean Architecture**.

Proponowany podział rozwiązania:

  -----------------------------------------------------------------------
  Projekt                             Odpowiedzialność
  ----------------------------------- -----------------------------------
  `PelletMonitor.Domain`              Encje, obiekty domenowe i
                                      podstawowe niezmienniki.

  `PelletMonitor.Application`         Przypadki użycia, serwisy
                                      aplikacyjne, walidacja operacji i
                                      interfejsy repozytoriów.

  `PelletMonitor.Infrastructure`      SQLite, EF Core, implementacje
                                      repozytoriów, logowanie i
                                      integracje zewnętrzne.

  `PelletMonitor.Presentation`        ViewModels, prezentacja danych i
                                      logika interakcji interfejsu.

  `PelletMonitor.App`                 Uruchamianie aplikacji,
                                      konfiguracja hosta, składanie
                                      zależności i zasoby platformowe.

  `PelletMonitor.Domain.Tests`        Testy jednostkowe domeny.

  `PelletMonitor.Application.Tests`   Testy jednostkowe serwisów i
                                      przypadków użycia.

  `PelletMonitor.Integration.Tests`   Projekt na testy integracyjne, bez
                                      przyjętego obowiązku szerokiego
                                      pokrycia na obecnym etapie.
  -----------------------------------------------------------------------

Zależności powinny być skierowane do wewnątrz. Domain nie zależy od
pozostałych projektów. Infrastructure implementuje abstrakcje
zdefiniowane w Application.

### 7.2. Repository Pattern i Unit of Work

Przyjęto stosowanie Repository Pattern oraz Unit of Work.

-   Interfejsy repozytoriów są definiowane w Application.
-   Implementacje repozytoriów znajdują się w Infrastructure.
-   Unit of Work odpowiada za zatwierdzanie spójnego zestawu zmian.
-   Application nie odwołuje się bezpośrednio do `DbContext`.
-   EF Core i SQLite pozostają szczegółami infrastruktury.

Samo zastąpienie repozytorium w fazie 4 nie zapewni pełnej
synchronizacji. Synchronizacja będzie wymagała osobnego mechanizmu
obejmującego API, identyfikację zmian, konflikty i pracę offline.

### 7.3. Identyfikatory

Przyjęto `Guid` jako typ identyfikatorów encji.

-   Identyfikatory są generowane lokalnie.
-   Identyfikator pozostaje stabilny przez cały cykl życia encji.
-   Rozwiązanie jest przygotowane do późniejszej synchronizacji danych
    pomiędzy urządzeniami.

### 7.4. Serwisy aplikacyjne

Przyjęto Application Services zamiast CQRS/MediatR.

Przykładowe serwisy: - `SeasonService`; - `RefillService`; -
`StatisticsService`; - `DashboardService`; - `BackupService`.

Serwisy realizują operacje aplikacyjne, korzystając z repozytoriów i
Unit of Work. Nie wprowadzamy na obecnym etapie MediatR ani odrębnej
architektury opartej na rozdzielonych komendach i zapytaniach.

### 7.5. Walidacja

Główna walidacja operacji i reguł biznesowych znajduje się w
Application.

-   Domain odpowiada za podstawowe niezmienniki modelu.
-   Application waliduje operacje, ich kontekst i reguły biznesowe, np.
    poprawność sezonu i chronologię wpisów.
-   Presentation realizuje walidację formularzy i prezentuje komunikaty
    użytkownikowi.

### 7.6. Obsługa błędów

Przyjęto wyjątki jako standardowy mechanizm sygnalizowania błędów.

-   Serwisy Application zgłaszają wyjątki w przypadku niepowodzenia
    operacji.
-   Wyjątki biznesowe i techniczne powinny być rozróżnialne.
-   Presentation przechwytuje błędy i prezentuje odpowiednie komunikaty.
-   Nieoczekiwane błędy są logowane.
-   Nie stosujemy wyjątków do zwykłego sterowania przepływem.
-   Result Pattern nie jest przyjętym standardem dla całej aplikacji.

### 7.7. Asynchroniczność

Przyjęto asynchroniczność dla operacji wejścia/wyjścia.

-   Repozytoria i serwisy Application udostępniają metody asynchroniczne
    tam, gdzie wykonują I/O.
-   Operacje EF Core/SQLite i przyszłe wywołania API nie mogą blokować
    interfejsu.
-   `CancellationToken` jest stosowany tam, gdzie ma zastosowanie.
-   Czysto obliczeniowa logika domenowa nie musi być sztucznie
    asynchroniczna.

### 7.8. Testy automatyczne

Przyjęto wariant ograniczający obowiązkowe testowanie przede wszystkim
do Domain i Application.

-   Domain -- testy jednostkowe reguł i niezmienników domenowych.
-   Application -- testy jednostkowe serwisów z repozytoriami testowymi
    lub mockowanymi.
-   Infrastructure -- brak obowiązku szerokiego pokrycia testami na
    obecnym etapie.
-   Presentation -- brak obowiązku testowania ViewModels na obecnym
    etapie.
-   Testy integracyjne i end-to-end nie są obecnie wymagane jako
    standard.

Priorytetem testów jest zabezpieczenie poprawności obliczeń zużycia,
chronologii sezonów oraz -- w fazie 2 -- rozliczeń zapasu i kosztów.

------------------------------------------------------------------------

## 8. Proponowany stos technologiczny

Poniższy stos pochodzi z wcześniejszej propozycji technicznej. Nie
wszystkie jego elementy zostały jeszcze ostatecznie zatwierdzone.

  ------------------------------------------------------------------------------------------
  Obszar                  Proponowana technologia                    Status
  ----------------------- ------------------------------------------ -----------------------
  Język                   C#                                         Propozycja

  Platforma               .NET 10                                    Propozycja

  UI                      Avalonia UI                                Do potwierdzenia

  Definicja widoków       XAML                                       Propozycja

  Architektura UI         MVVM                                       Propozycja

  MVVM Toolkit            CommunityToolkit.Mvvm                      Do potwierdzenia

  Architektura aplikacji  Clean Architecture                         **Przyjęta**

  Repository Pattern +    Własne abstrakcje                          **Przyjęte**
  Unit of Work                                                       

  Serwisy aplikacyjne     Application Services                       **Przyjęte**

  Dependency Injection    Microsoft.Extensions.DependencyInjection   Do decyzji

  Baza lokalna            SQLite                                     Przyjęta dla faz 1--3

  ORM                     Entity Framework Core                      Propozycja

  Logowanie               Serilog                                    Propozycja
  ------------------------------------------------------------------------------------------

------------------------------------------------------------------------

## 9. Model domenowy -- zarys

Główne encje i obszary danych:

  -----------------------------------------------------------------------
  Encja                   Odpowiedzialność        Faza
  ----------------------- ----------------------- -----------------------
  `Hopper`                Zasobnik peletu         1

  `Season`                Sezon grzewczy          1
                          przypisany do zasobnika 

  `RefillEntry`           Wpis `SeasonStart`,     1
                          `Regular` lub           
                          `SeasonEnd`             

  `Settings`              Ustawienia, m.in.       1
                          domyślna waga worka i   
                          pojemność               

  `PelletPurchase`        Rzeczywisty zakup       2
                          peletu                  

  `InitialStock`          Początkowy stan         2
                          ewidencjonowanego       
                          zapasu                  

  Dane pogodowe           Historia temperatur i   3
                          dane powiązane z        
                          lokalizacją/datą        

  Dane synchronizacji     Metadane zmian,         4
                          synchronizacji i        
                          użytkowników            
  -----------------------------------------------------------------------

Podstawowa relacja:

`Hopper → Season → RefillEntry`

Model przewiduje wiele zasobników, mimo że interfejs fazy 1 obsługuje
jeden.

Dzienne zużycie, statystyki i koszty powinny być wyliczane na podstawie
danych źródłowych, a nie utrzymywane jako niezależne, ręcznie
aktualizowane rekordy -- chyba że późniejsza decyzja projektowa uzasadni
cache lub materializację wyników.

------------------------------------------------------------------------

## 10. Wygląd i UX

Przyjęty kierunek wizualny: nowoczesny i minimalistyczny. Wcześniejsze
inspiracje: - Linear; - Notion; - Raycast.

Planowane motywy: - jasny; - ciemny.

Interfejs MVP powinien obsługiwać polski i angielski. Polska wersja
językowa jest podstawowa, a angielska musi być dostępna od pierwszego
release'u.

Minimalny zestaw ekranów MVP:

-   dashboard;
-   lista i obsługa sezonów;
-   lista i obsługa wpisów;
-   statystyki;
-   ustawienia.

Nawigacja: na Windows przewidziany jest panel boczny, na Androidzie
dolna nawigacja. Szczegóły układu, formularzy i zachowania
responsywnego zostaną doprecyzowane podczas implementacji.

------------------------------------------------------------------------

## 11. Zasady projektowe

1.  Zużycie peletu jest estymowane na podstawie wpisów uzupełnień, a nie
    rzeczywistych pomiarów.
2.  Wpisy zachowują własne dane historyczne, w tym wagę worka.
3.  Zmiany danych historycznych powodują ponowne przeliczenie zależnych
    statystyk i kosztów.
4.  Nie tworzymy fikcyjnych zakupów ani nie przypisujemy nieznanych
    kosztów.
5.  Obliczenia powinny być deterministyczne i możliwe do odtworzenia na
    podstawie zapisanych danych.
6.  Logika biznesowa pozostaje niezależna od interfejsu użytkownika.
7.  Fazy 1--3 działają lokalnie i nie wymagają synchronizacji.
8.  Architektura powinna umożliwiać dodanie backendu i synchronizacji w
    fazie 4.
9.  Nie zapisujemy dziennego zużycia jako niezależnych rekordów
    źródłowych.
10. Rozszerzenia kolejnych faz nie powinny wymuszać niepotrzebnego
    przepisywania wcześniejszych modułów.

------------------------------------------------------------------------

## 12. Decyzje i kwestie otwarte

### 12.1. Decyzje przyjęte

-   Projekt jest podzielony na cztery fazy.
-   Faza 1 obsługuje jeden zasobnik w UI, ale model od początku
    uwzględnia wiele zasobników.
-   Dane w fazach 1--3 są przechowywane lokalnie w SQLite.
-   Faza 4 wykorzysta bazę w chmurze, backend API i synchronizację.
-   Przyjęto Clean Architecture.
-   Przyjęto Repository Pattern i Unit of Work.
-   Identyfikatory encji są typu `Guid`.
-   Przyjęto Application Services zamiast CQRS/MediatR.
-   Główna walidacja operacji znajduje się w Application.
-   Wyjątki są standardowym mechanizmem sygnalizowania błędów.
-   Operacje I/O są asynchroniczne.
-   Testy automatyczne koncentrują się na Domain i Application.
-   `SeasonStart` oznacza pełny zasobnik albo zapisuje początkową ilość
    peletu.
-   `SeasonEnd` oznacza pełny zasobnik po uzupełnieniu.
-   Zużycie jest wyliczane dynamicznie z wpisów.
-   Dopuszczone są wpisy wsteczne tylko wewnątrz sezonu.
-   Dni są unikalne: jeden wpis może być zapisany na jedną datę.
-   Wpisy z datą przyszłą są niedozwolone.
-   MVP fazy 1 jest dwujęzyczny: polski i angielski.
-   MVP zawiera: dashboard, sezony, wpisy, statystyki i ustawienia.
-   Backup i restore są wyłączone z MVP fazy 1 i zrealizowane jako
    dalsza funkcjonalność fazy 1.
-   Zakupy i zużycie stanowią odrębne obszary domenowe.
-   W fazie 2 wycena zapasu wykorzystuje średnią ważoną.
-   Niedobór zapasu nie powoduje tworzenia fikcyjnego zakupu ani
    przypisywania nieznanego kosztu.

### 12.2. Otwarte kwestie

**Architektura i technologia** - ostateczne zatwierdzenie Avalonia UI; -
ostateczne zatwierdzenie MVVM i CommunityToolkit.Mvvm; - wybór
Dependency Injection -- Microsoft.Extensions.DependencyInjection lub
ręczne tworzenie obiektów (pytanie pozostaje otwarte); - ostateczne
zatwierdzenie EF Core i Serilog; - konfiguracja aplikacji i zarządzanie
ustawieniami; - migracje i wersjonowanie lokalnej bazy SQLite; -
szczegółowy sposób implementacji backupu i restore.

**Faza 1** - szczegółowy model danych i ograniczenia bazy; - szczegóły
formularzy i komunikatów walidacyjnych; - wybór biblioteki wykresów i
doprecyzowanie kart dashboardu; - szczegóły scenariuszy błędów I/O i
nieudanych przeliczeń; - polityka migracji lokalnej bazy SQLite.

**Faza 2** - szczegółowy przebieg przeliczania zapasu w sytuacjach
brzegowych; - prezentacja cen jednostkowych i kosztów niekompletnych; -
szczegóły edycji i usuwania danych historycznych.

**Faza 3** - dostawca API pogodowego; - częstotliwość pobierania
danych; - zakres danych historycznych i prognozy; - lokalizacja i sposób
jej konfiguracji.

**Faza 4** - dostawca chmury; - technologia backendu; - model kont i
uprawnień; - protokół synchronizacji; - rozwiązywanie konfliktów; -
zachowanie podczas pracy offline; - migracja danych lokalnych; -
bezpieczeństwo i zdalne kopie zapasowe.

------------------------------------------------------------------------

## 13. Status dokumentu

Dokument przedstawia stan ustaleń na 23 grudnia 2026 r. Decyzje
oznaczone jako przyjęte są podstawą dalszego projektowania. Elementy
opisane jako propozycje lub kwestie otwarte nie powinny być traktowane
jako ostatecznie zatwierdzone.

Faza 1 ma już doprecyzowane podstawowe zasady domenowe: model sezonu,
chronologię wpisów, rejestrację uzupełnień, metodę obliczania zużycia,
dashboard, historię, statystyki i MVP UI.

Następne prace przed implementacją powinny obejmować finalizację stosu
technologicznego, szczegółowy model danych SQLite, przypadki użycia i
testy domenowe oraz formularzy interfejsu. Backup i restore pozostają poza MVP
fazy 1 i są dostępne jako jego późniejsze rozszerzenie.
