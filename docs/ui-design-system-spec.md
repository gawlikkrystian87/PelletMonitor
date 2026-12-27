# Pellet Monitor - specyfikacja Design Systemu

## 1. Cel i zakres

Dokument opisuje wyniki fazy A (analizy), wynik fazy B (specyfikacji) oraz
stan wdrożenia fazy D dla interfejsu `Dark Industrial UI`.

Specyfikacja obejmuje Windows i Android jako wspólny UI Avalonia, bez zmian
logiki domenowej, aplikacyjnej, persystencji SQLite ani istniejacych ViewModeli.
Faza pierwsza nie wprowadza nowych funkcji biznesowych ani zaleznosci NuGet.

## 1.1. Stan implementacji

Zaimplementowano centralne zasoby i klasy prezentacyjne w
`src/PelletMonitor.Presentation/App.axaml`, wraz z migracją głównego widoku
`src/PelletMonitor.Presentation/Views/MainView.axaml`.

- Paleta Dark Industrial jest centralna i wykorzystywana przez DynamicResource.
- Przyciski mają warianty Primary, Secondary, Ghost i Destructive oraz rozmiary
  Small, Medium i Large.
- Pola TextBox i ComboBox mają wspólny radius, wysokość, tło, border i stany
  hover/focus/disabled.
- Typografia jest rozdzielona na klasy `app-title`, `page-title`,
  `section-title`, `card-value`, `table-label`, `entry-type` i `text-secondary`.
- Odstępy, promienie, padding kart i wysokości kontrolek wykorzystują zasoby
  `AppSpacing*`, `AppCornerRadius*`, `AppCardPadding` i `AppControlHeight*`.

## 2. Analiza aktualnego UI

### 2.1. Architektura i wersje

- Wszystkie projekty aplikacji docelowo korzystaja z `.NET 10`.
- Avalonia oraz powiazane pakiety sa utrzymane w wersji `12.2.2`.
- Presentation jest wspólna dla Windows i Androida.
- Desktop jest hostowany przez `PelletMonitor.App`, Android przez
  `PelletMonitor.App.Android`.
- Główna implementacja ekranu znajduje sie w
  `src/PelletMonitor.Presentation/Views/MainView.axaml`.
- Oba ekrany desktopowe i mobilna nawigacja sa obecne w jednym `MainView`;
  widocznosc rozdziela je poprzez bindingi `ShowDesktopNavigation`,
  `ShowAndroidNavigation` i `IsAndroid`.
- Dane i operacje sa przekazywane przez istniejace klasy ViewModel; widok
  nie powinien przejmować logiki domenowej ani walidacji.

### 2.2. Aktualne zasoby i style

Aktualny `App.axaml` zawiera:

- siedem lokalnych zasobów kolorów,
- globalne style dla kart `surface-card` i `form-card`,
- klasę przycisku `primary`,
- klasę nawigacji `nav-button` z stanem aktywnym,
- podstawowe style `TextBox` i `ComboBox`,
- motyw `Fluent2Theme` i domyślnie ciemny wariant aplikacji.

Istniejąca paleta jest zblizona do kierunku Dark Industrial UI, ale nie pokrywa
pelnego zestawu tokenów:

- brakuje kolorów pressed, border strong, text secondary/muted, disabled,
  success, warning i danger;
- brakuje reuzywalnych tokenów dla typografii, odstępów, radiusów i wysokosci;
- style sa rozproszone miedzy `App.axaml` i lokalnymi deklaracjami `MainView`;
- kilka kart i przycisków korzysta z lokalnych lub domyslnych wartosci.

### 2.3. Aktualny `MainView`

`MainView` posiada już główne obszary funkcjonalne:

- staly sidebar o 220 px na desktopie,
- content area z przewijaniem,
- ekran ustawień i kopii zapasowej,
- ekran uzupełnień,
- statystyki i dashboard,
- akcje sezonu,
- historię wpisów,
- formularze nowego sezonu i uzupełnienia,
- formularz edycji wpisów granicznych,
- dolną nawigację Android.

Lista sezonów jest aktualnie tworzona dwukrotnie: raz w sidebarze i raz w
mobilnej sekcji. W fazie implementacji obie instancje powinny korzystać ze
spójnego stylu nawigacji, bez zmiany bindingów i VM.

### 2.4. Kontrolki niestandardowe

Nie zidentyfikowano osobnych kontrolek Avalonia ani ControlTheme poza stylem
XAML. Istnieje tylko pomocnicze formatowanie liczb
`NumericTextFormatter.cs`. Formatowanie wartości nie powinno być zastępowane
nowymi kontrolkami, chyba że Avalonia nie pozwoli uzyskać wymaganych stanów
bez zmiany istniejącego modelu danych.

## 3. Proponowana struktura zasobów

Zalecana struktura opiera się na wbudowanych mechanizmach Avalonia:

```text
src/PelletMonitor.Presentation/
  Themes/
    ColorTokens.axaml
    TypographyTokens.axaml
    LayoutTokens.axaml
    ControlThemes.axaml
  Views/
    MainView.axaml
    MainWindow.axaml
  App.axaml
```

Jeżeli Avalonia nie wymaga rozbicia zasobów na osobne pliki, możliwe jest
zachowanie `App.axaml` jako agregatora z `ResourceInclude` i pozostałych
plików jako pojedynczych `ResourceDictionary`. Nie należy duplikować tych
samych wartości w obu układach.

### 3.1. Agregacja zasobów

`App.axaml` powinien:

1. podłączyć centralne zasoby,
2. utrzymać `Fluent2Theme`,
3. ustawić domyślny wariant motywu,
4. udostępnić globalne klasy i style,
5. nie zawierać wielu równoległych definicji tej samej wartości.

## 4. Design tokens

### 4.1. Kolory

| Token | Wartość | Zastosowanie |
|---|---|---|
| `AppBackgroundBrush` | `#0B1422` | główne tło |
| `AppSidebarBrush` | `#101D2D` | sidebar |
| `AppSurfaceBrush` | `#172232` | karty i kontenery |
| `AppSurfaceElevatedBrush` | `#111B2B` | formularze i sekcje zagnieżdzone |
| `AppInputBackgroundBrush` | `#202C3B` | pola formularzy |
| `AppBorderBrush` | `#2B394B` | obramowania |
| `AppBorderStrongBrush` | `#394A60` | mocne obramowania i focus |
| `AppAccentBrush` | `#FF7817` | główna akcja |
| `AppAccentHoverBrush` | `#FF8A35` | hover |
| `AppAccentPressedBrush` | `#E9650B` | pressed |
| `AppTextPrimaryBrush` | `#F1F4F8` | główny tekst |
| `AppTextSecondaryBrush` | `#AAB6C6` | tekst pomocniczy |
| `AppTextMutedBrush` | `#718198` | tekst drugorzędny |
| `AppDisabledBrush` | `#263244` | nieaktywne kontrolki |
| `AppSuccessBrush` | `#36B37E` | sukces |
| `AppWarningBrush` | `#E9AA42` | ostrzeżenie |
| `AppDangerBrush` | `#E05252` | usunięcie i błędy |

Istniejące nazwy zasobów, takie jak `AppBackgroundBrush`, `AppSidebarBrush`,
`AppSurfaceBrush`, `AppBorderBrush` i `AppAccentBrush`, powinny pozostać
kompatybilne z aktualnymi widokami. Zmiana implementacji barw nie może
jednocześnie zmieniać ViewModeli ani logiki.

### 4.2. Typografia

Wydzielić style tekstu zamiast powielać rozmiary w `MainView`:

- nagłówek aplikacji: 16 px, SemiBold,
- nagłówek strony: 24 px, Bold,
- nagłówek sekcji: 18 px, SemiBold,
- nagłówek karty/statystyki: 18–20 px, SemiBold,
- tekst pomocniczy: 12–14 px,
- tekst podstawowy: 14 px,
- tekst tabeli/wiersza: 14 px,
- etykieta drobna: 11 px.

Użyć istniejącego fontu Inter lub domyślnego fontu Fluent2, bez wprowadzania
dodatkowych zależności.

### 4.3. Odstępy, promienie i wysokości

- padding głównego content area: 20–24 px,
- odstęp kart: 14–16 px,
- padding kart: 16 px,
- odstęp kontrolek formularza: 10–12 px,
- radius kart: 12 px,
- radius formularzy i przycisków: 8 px,
- przycisk Small: 30–32 px,
- przycisk Medium: 36–38 px,
- przycisk Large: 42–44 px,
- domyślny przycisk: Medium,
- TextBox/ComboBox/DatePicker: wspólna wysokość około 36–38 px.

## 5. Komponenty i warianty

### 5.1. Przyciski

Wszystkie przyciski powinny korzystać ze wspólnego stylu bazowego i klas:

- `button-primary`,
- `button-secondary`,
- `button-ghost`,
- `button-destructive`,
- opcjonalnie `button-small`, `button-medium`, `button-large`.

Warianty:

- Primary: `AppAccentBrush`, biały tekst, `AppAccentHoverBrush` przy hover,
  `AppAccentPressedBrush` podczas press.
- Secondary: `AppSurfaceElevatedBrush`, `AppBorderBrush`, jasny tekst.
- Ghost: transparentne tło, brak wyraźnego obramowania.
- Destructive: `AppDangerBrush` lub czerwony akcent bez jaskrawego kontrastu.

Stany wspólne: default, hover, pressed, keyboard focus, disabled. Disabled
musi zachować czytelny limit kontrastu i ustawiony stan `IsEnabled=false`.

W `MainView` należy zastąpić domyślne przyciski wariantami Secondary lub
Destructive tylko tam, gdzie semantyka jest niejednoznaczna, np. Anuluj,
Zamknij sezon i Usuń.

### 5.2. Pola formularzy

Spójny wygląd i stany dla:

- `TextBox`,
- `NumericBox`, jeśli zostanie dodany jako kontrolka Avalonia bez nowej
  biblioteki,
- `DatePicker`,
- `ComboBox`,
- `CheckBox`,
- `RadioButton`,
- `ToggleSwitch`,
- `SegmentedControl`, tylko jeśli istniejący lub standardowy odpowiednik
  Avalonia pozwoli dodać kontrolkę bez logiki aplikacyjnej.

Każde pole musi mieć wspólne tło, border, radius i wysokość. Stan invalid
powinien używać `AppDangerBrush`; stan disabled `AppDisabledBrush`.

Numeric/text input może zachować istniejące bindingi i ograniczać format
poprzez warstwę ViewModel. Nie należy przenosić reguł domenowych do XAML.

### 5.3. Karty

Dwie prawne klasy karty:

- `.surface-card`: `AppSurfaceBrush`, border, radius 12, padding 16;
- `.form-card`: `AppSurfaceElevatedBrush`, border opcjonalny, radius 12,
  padding 16.

Karty statystyk powinny mieć identyczną wysokość i układ w obrębie jednego
rzędu. Przy węższym oknie powinna być stosowana zmiana układu lub wrap,
bez rozszerzania treści poza content area.

### 5.4. Listy i tabela historii

Nagłówek historii utrzymuje trzy kolumny:

1. Data i typ wpisu,
2. Liczba worków,
3. Waga w kg.

Wiersze powinny mieć:

- stałą minimalną wysokość,
- pełną szerokość,
- subtelny separator,
- hover,
- wyraźny typ wpisu,
- wyróżnienie zakończenia sezonu kolorem tekstu/borderem bez dekoracji.

`SeasonStart`, `Regular` i `SeasonEnd` zachowują obecne znaczenie i bindingi.

### 5.5. Nawigacja

- sidebar ma szerokość 220 px i pełną wysokość,
- aktywna pozycja ma pomarańczowe tło,
- hover rozjaśnia delikatnie tło,
- disabled nie zmienia wyglądu aktywnych pozycji,
- nazwa aplikacji jest jedyną treścią brandingową,
- lista sezonów pojawia się tylko na ekranie Uzupełnienia,
- nie dodaje się profilu, avatara ani fikcyjnych danych użytkownika.

### 5.6. Dialogi i komunikaty

Miejsca formularzy są aktualnie renderowane jako karty w treści, nie jako
osobne okna. Migracja może zachować ten model, ale dialogowe formularze
powinny korzystać z:

- ciemnego `AppSurfaceElevatedBrush`,
- centralnego nagłówka,
- Primary dla akcji potwierdzającej,
- Secondary dla anulowania,
- Destructive dla operacji usuwania,
- komunikatów success/warning/danger opartych o centralne tokeny.

## 6. Lista kontrolek do ujednolicenia

1. Button i cztery warianty.
2. TextBox.
3. ComboBox.
4. CheckBox.
5. RadioButton, jeżeli zostanie użyty w aktualnym XAML.
6. ToggleSwitch, jeżeli zostanie użyty w aktualnym XAML.
7. DatePicker dla dat granicznych.
8. ProgressBar stanu zasobnika.
9. Cards.
10. ListBox/wiersze historii.
11. Navigacja desktop i Android.
12. Formularze i komunikaty.
13. Wyróżnienia typów wpisów.

## 7. Potencjalne problemy

1. Jeden duży `MainView` utrudnia utrzymanie i migrację.
2. Klasy stylów nie pokrywają wszystkich stanów.
3. Istnieją dwa warianty nawigacji sezonów dla desktopu i Androida.
4. Statystyki są ułożone w trzech kolumnach bez responsywnego przepływu.
5. Formularze używają mieszanych marginów i MinWidth zamiast wspólnych tokenów.
6. Niespójne nazwy zasobów i lokalne wartości kolorów mogą utrudniać zmianę
   motywu.
7. Avalonia 12 może mieć inne nazewnictwo pseudoklas i szablonów niż starsze
   wersje. Przed implementacją należy zweryfikować build i docelowy szablon
   Fluent2.
8. Migracja nie może zmienić bindingów ani istniejacych nazw tekstów
   lokalizowanych.
9. Android wymaga zachowania dostępności i obsługi dotyku przy ponownym
   stylowaniu.

## 8. Pliki do zmiany w fazie implementacji

### Prawdopodobne pliki nowej struktury

- `src/PelletMonitor.Presentation/App.axaml`
- `src/PelletMonitor.Presentation/Themes/ColorTokens.axaml`
- `src/PelletMonitor.Presentation/Themes/TypographyTokens.axaml`
- `src/PelletMonitor.Presentation/Themes/LayoutTokens.axaml`
- `src/PelletMonitor.Presentation/Themes/ControlThemes.axaml`

Nazwy i podział mogą zostać dostosowane do składni Avalonia po utworzeniu
minimalnego planu, ale wartość i odpowiedzialność zasobów muszą pozostać
centralne.

### Aktualizacje istniejących widoków

- `src/PelletMonitor.Presentation/Views/MainView.axaml`
- `src/PelletMonitor.Presentation/Views/MainWindow.axaml`
- ewentualnie `NumericTextFormatter.cs`, tylko do stylowania lub formatowania
  tekstu; bez logiki domenowej.

### Dokumentacja

- `docs/ui-design-system-spec.md`
- ten dokument nie zmienia statusów backlogu ani Requirements.

## 9. Elementy możliwe do ponownego użycia

- istniejący layout dwukolumnowy desktopu,
- `ShowDesktopNavigation` i `ShowAndroidNavigation`,
- klasy `surface-card` i `form-card`,
- baza `AppAccentBrush` i `AppAccentHoverBrush`,
- bindingi statystyk, formularzy i nawigacji,
- istniejący `UiText` i zasoby PL/EN,
- `NumericTextFormatter`,
- istniejace style `TextBox`, `ComboBox`, `Button.primary` i `nav-button`,
- istniejace typy wpisów i ich wyróżnienia w historii.

Zmiany powinny być czysto prezentacyjne lub dotyczyć struktury XAML.

## 10. Plan migracji ekranów

### Etap 1 - fundament

1. Dodać centralne zasoby kolorów i tokenów layoutu.
2. Ujednolicić nazwy zasobów bez rozbijania obecnych bindingów.
3. Utworzyć bazowe style przycisków i pól formularzy.
4. Zdefiniować typografie i stany interakcji.

### Etap 2 - komponenty

1. Zastąpić domyślne przyciski wariantami Primary/Secondary/Ghost/Destructive.
2. Ujednolicić karty i typografie.
3. Ujednolicić TextBox, ComboBox i CheckBox.
4. Ujednolicić lista historii i wiersze wpisów.
5. Ujednolicić nawigację desktop i Android.

### Etap 3 - ekrany

1. Zmigrować ekran ustawień i kopii zapasowej.
2. Zmigrować dashboard i karty statystyk.
3. Zmigrować sekcję Akcje i historię.
4. Zmigrować formularze nowego sezonu i uzupełnienia.
5. Zmigrować edytory SeasonStart, Regular i SeasonEnd.
6. Sprawdzić responsywność przy minimalnej szerokości okna.

### Etap 4 - weryfikacja

1. Build całego rozwiązania dla Windows.
2. Build projektu Android, jeśli środowisko Android SDK jest dostępne.
3. Uruchomienie istniejących testów Domain i Application.
4. Ręczna weryfikacja hover, pressed, focus i disabled.
5. Weryfikacja formularzy, lokalizacji i nawigacji.
6. Potwierdzenie, że istniejące akcje i walidacje nie uległy regresji.

## 11. Ryzyka i ograniczenia

- Zmiana stylów Fluent2 może wpłynąć na szablony standardowych kontrolek.
- Zbyt duża refaktoryzacja `MainView` może dotknąć istniejących bindingów.
- Ręczne zmiany responsywności mogą utrudnić widok Android.
- Brak fizycznego projektu Figma nie zmienia faktu, że tekstowa specyfikacja
  definiuje wymagania wizualne i funkcjonalne.
- Nie należy dodawać nowych zależności ani kontrolki, dopóki standardowa
  kontrolka Avalonia nie zapewnia wymaganych stanów.

## 12. Kryterium akceptacji specyfikacji

Przed fazą implementacji należy zatwierdzić:

- paletę i nazwy tokenów,
- strukturę plików zasobów,
- klasy i warianty przycisków,
- plan migracji ekranów,
- zakres zmian oraz ryzyka,
- brak zmian w logice domenowej i aplikacyjnej.
