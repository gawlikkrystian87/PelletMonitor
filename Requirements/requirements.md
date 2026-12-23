# Pellet Monitor

## Specyfikacja projektu -- stan na 23.12.2026

**Status:** Dokument roboczy -- aktualny stan ustaleń\
**Wersja dokumentu:** 0.5\
**Platformy docelowe:** Windows Desktop, Android\
**Język aplikacji:** polski (założenie do potwierdzenia na etapie UX)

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
                                      danych i ręczny backup/restore.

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
zapisu.

### 3.2. Sezony grzewcze

Sezony są definiowane ręcznie przez użytkownika. Sezon reprezentuje
okres, dla którego rozliczane jest zużycie peletu.

Sezon zawiera co najmniej: - identyfikator; - nazwę; - datę
rozpoczęcia; - datę zakończenia; - powiązane wpisy uzupełnień; -
powiązanie z zasobnikiem.

Każdy sezon rozpoczyna się i kończy przy założeniu pełnego zasobnika.

#### Typy wpisów

  -----------------------------------------------------------------------
  Typ                                 Znaczenie
  ----------------------------------- -----------------------------------
  `SeasonStart`                       Rozpoczęcie sezonu z pełnym
                                      zasobnikiem.

  `Regular`                           Standardowe uzupełnienie zasobnika
                                      do pełna.

  `SeasonEnd`                         Zamknięcie sezonu -- zasobnik
                                      zostaje uzupełniony do pełna.
  -----------------------------------------------------------------------

Każdy sezon musi zawierać dokładnie jeden wpis `SeasonStart` oraz jeden
wpis `SeasonEnd`.

#### Reguły chronologii

1.  Sezon rozpoczyna się wpisem `SeasonStart`.
2.  Wpisy `Regular` muszą znajdować się pomiędzy `SeasonStart` i
    `SeasonEnd`.
3.  Sezon kończy się wpisem `SeasonEnd`.
4.  Nie można rozpocząć kolejnego sezonu, dopóki poprzedni nie zostanie
    zamknięty.
5.  Aplikacja blokuje operacje naruszające chronologię.
6.  Możliwe jest dodawanie wpisów z datą wsteczną.
7.  Możliwa jest edycja dat istniejących wpisów, jeśli po zmianie
    chronologia pozostaje poprawna.

#### Edycja i usuwanie

-   `SeasonStart` i `SeasonEnd` nie mogą być usuwane; można edytować ich
    daty.
-   Wpisy `Regular` można edytować i usuwać, również w zamkniętym
    sezonie.
-   Zmiana lub usunięcie wpisu powoduje ponowne obliczenie zależnych
    statystyk.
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

### 3.4. Obliczanie zużycia

Zużycie w okresie pomiędzy kolejnymi wpisami jest równe ilości peletu
dodanej podczas późniejszego wpisu.

Przykład: - 1 stycznia -- `SeasonStart`, pełny zasobnik; - 10 stycznia
-- dodano 30 kg; - 20 stycznia -- dodano 45 kg.

Wynik: - okres 1--10 stycznia: 30 kg zużycia; - okres 10--20 stycznia:
45 kg zużycia.

`SeasonStart` nie generuje zużycia. `SeasonEnd` rozlicza ostatni okres
sezonu. Zużycie nie jest dzielone proporcjonalnie pomiędzy sezony.

#### Zużycie dzienne

-   Średnie zużycie dzienne jest wyliczane przez równomierne rozłożenie
    ilości zużytej w danym okresie.
-   Jest to estymacja, a nie rzeczywisty pomiar.
-   Dzienne zużycie nie jest zapisywane jako osobny rekord.
-   Statystyki są wyliczane dynamicznie na podstawie wpisów źródłowych.

### 3.5. Dashboard

Dashboard jest głównym ekranem aplikacji. W fazie 1 prezentuje
informacje dotyczące aktualnego sezonu, w szczególności: -
nazwę/identyfikację aktualnego sezonu; - łączne zużycie peletu w kg; -
średnie dzienne zużycie w kg/dzień; - liczbę dni od ostatniego
uzupełnienia; - datę i ilość ostatniego uzupełnienia.

Informacje o stanie zapasu, cenie i kosztach należą do fazy 2.

### 3.6. Historia uzupełnień

Historia powinna oferować dwa sposoby prezentacji: 1. widok
tabelaryczny; 2. widok osi czasu.

Oba widoki powinny być dostępne na Windows i Androidzie. Szczegóły
filtrów, sortowania i wyszukiwania pozostają do ustalenia.

### 3.7. Statystyki

Faza 1 obejmuje analizę zużycia na podstawie wpisów: - zużycie w
poszczególnych sezonach; - średnie dzienne zużycie; - zużycie w
wybranych okresach; - porównanie sezonów.

Szczegółowy zakres wykresów i filtrów pozostaje do ustalenia.

### 3.8. Lokalna kopia zapasowa

W fazie 1 aplikacja zapewnia ręczne: - eksportowanie danych do pliku
kopii zapasowej; - odtwarzanie danych z kopii zapasowej.

Format pliku, walidacja kopii, obsługa niezgodnych wersji i zachowanie
przy odtwarzaniu istniejącej bazy wymagają doprecyzowania.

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

Szczegóły nawigacji, układu ekranów, formularzy i zachowania
responsywnego pozostają do ustalenia. Interfejs powinien uwzględniać
zarówno Windows Desktop, jak i Android.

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
-   Wpisy `SeasonStart` i `SeasonEnd` oznaczają pełny zasobnik.
-   Zużycie jest wyliczane dynamicznie z wpisów.
-   Zakupy i zużycie stanowią odrębne obszary domenowe.
-   W fazie 2 wycena zapasu wykorzystuje średnią ważoną.
-   Niedobór zapasu nie powoduje tworzenia fikcyjnego zakupu ani
    przypisywania nieznanego kosztu.
-   W fazie 1 przewidziano ręczny eksport i odtwarzanie kopii zapasowej.

### 12.2. Otwarte kwestie

**Architektura i technologia** - ostateczne zatwierdzenie Avalonia UI; -
ostateczne zatwierdzenie MVVM i CommunityToolkit.Mvvm; - wybór
Dependency Injection -- Microsoft.Extensions.DependencyInjection lub
ręczne tworzenie obiektów (pytanie pozostaje otwarte); - ostateczne
zatwierdzenie EF Core i Serilog; - konfiguracja aplikacji i zarządzanie
ustawieniami; - migracje i wersjonowanie lokalnej bazy SQLite; -
szczegółowy sposób implementacji backupu i restore.

**Faza 1** - szczegółowy model danych i ograniczenia bazy; - nawigacja i
układ ekranów; - szczegółowy dashboard; - filtry, sortowanie i
wyszukiwanie historii; - zakres statystyk i wykresów; - szczegóły
walidacji formularzy; - zasady prezentacji dat i wartości liczbowych.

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

Dalsze prace powinny koncentrować się na dokończeniu wspólnych decyzji
architektonicznych, a następnie na szczegółowym doprecyzowaniu
funkcjonalności fazy 1.
