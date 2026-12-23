# Quick Reader

**Polski** | [English](README.en.md)

Aplikacja dla Windows, która prowadzi wzrok po tekście widocznym na ekranie. Zaznaczasz prostokąt, a program rozpoznaje w nim tekst (OCR), podświetla kolejne grupy słów i przyciemnia resztę. Gdy zbliża się do końca widocznego tekstu, sam przewija stronę kółkiem myszy.

Działa na obrazie z ekranu, więc nie wymaga wtyczek do przeglądarki, czytnika PDF ani edytora.

## Wymagania

- Windows 10 w wersji 2004 lub nowszej albo Windows 11
- .NET 10 SDK, tylko do uruchamiania ze źródeł
- co najmniej jeden język z obsługą OCR zainstalowany w Windows, najlepiej język czytanych tekstów

## Pobieranie

Pobierz plik ZIP ze strony [wydań](https://github.com/AdamSzerszen/quick-reader/releases), rozpakuj go i uruchom `QuickReader.exe`. .NET nie jest potrzebny. Program nie jest podpisany cyfrowo, więc przy pierwszym uruchomieniu Windows może pokazać ostrzeżenie SmartScreen.

## Uruchomienie ze źródeł

```
dotnet run --project src/QuickReader.App
```

Program po uruchomieniu nie otwiera okna. Jego ikona pojawia się w zasobniku systemowym.

## Użycie

1. Naciśnij `Ctrl+Alt+R` na monitorze, na którym jest kursor i tekst.
2. Zaznacz myszą jedną kolumnę tekstu.
3. Po odliczaniu czytaj podświetlane grupy słów.

| Klawisz | Działanie |
| --- | --- |
| `Ctrl+Alt+R` | zaznaczanie obszaru; w czasie czytania kończy czytanie |
| `Spacja` | pauza i wznowienie |
| `↑` / `↓` | tempo o 25 słów/min w górę lub w dół (zakres 100–900); zapisuje się w aktywnym profilu |
| `Esc` | anulowanie zaznaczania lub koniec czytania |

W czasie czytania `Spacja`, `↑`, `↓` i `Esc` sterują programem i nie docierają do innych aplikacji, także podczas pauzy.

Kursor myszy może leżeć w dowolnym miejscu. Jeśli przed przewinięciem jest poza zaznaczonym obszarem, program przenosi go tam na chwilę, przewija stronę i odstawia z powrotem. Czytanie trwa bez przerwy, a zakończysz je klawiszem `Esc`. Podczas pauzy możesz przewinąć stronę ręcznie, a program odszuka miejsce, w którym skończył.

## Ustawienia

Kliknij dwukrotnie ikonę w zasobniku albo wybierz z jej menu **Ustawienia…**. Okno konfiguracji od razu pokazuje podgląd zmian.

Ustawienia czytania są zapisane w profilach. Możesz mieć ich kilka, na przykład dla różnych osób lub rodzajów tekstu. Aktywny profil szybko zmienisz w menu ikony, w podmenu **Profil**.

Profil obejmuje:

- tempo
- największą liczbę słów w grupie (1–8)
- szerokość podświetlenia, czyli największą liczbę znaków w grupie (10–60)
- przyciemnienie reszty ekranu
- przyciemnienie bieżącego wiersza poza podświetloną grupą
- sposób podświetlenia: okienko, zakreślacz, podkreślenie lub ramka
- kolor zakreślacza, podkreślenia lub ramki
- margines wokół podświetlonych słów
- czcionkę podświetlonych słów: oryginalny wygląd z ekranu albo wybraną czcionkę
- wielkość podświetlonych słów (100–300% oryginału)

Oryginalny wygląd jest powiększany jak obraz. Po wybraniu innej czcionki program pokazuje tekst rozpoznany przez OCR, więc mogą pojawić się w nim literówki.

Skrót klawiszowy i język programu są wspólne dla wszystkich profili. Język to polski lub angielski. Ustawienie **Systemowy** wybiera polski na polskim Windows, a w pozostałych angielski. Tempo zmienione strzałkami w czasie czytania zapisuje się w aktywnym profilu.

Ustawienia są zapisane w pliku `%AppData%\QuickReader\settings.json`.

## Ograniczenia

- Zaznaczenie powinno obejmować jedną kolumnę. Słowa z sąsiednich kolumn zostaną połączone w jeden wiersz.
- E-booki przewracane strona po stronie nie są obsługiwane. Program tylko przewija kółkiem myszy.
- Okien działających jako administrator nie da się przewijać. Program przeczyta w nich tylko widoczny tekst.
- Wiersze ucięte przez górną lub dolną krawędź zaznaczenia są pomijane.

## Diagnostyka

Współrzędne `x,y,w,h` (lewy górny róg, szerokość, wysokość) podaje się w fizycznych pikselach ekranu.

```
dotnet run --project src/QuickReader.App -- --probe x,y,w,h plik.png
dotnet run --project src/QuickReader.App -- --read x,y,w,h log.txt [tempo]
```

- `--probe` zapisuje zrzut obszaru z ramkami wokół słów, a obok plik `.txt` z rozpoznanym tekstem i czasem OCR.
- `--read` od razu czyta podany obszar i zapisuje do pliku przeczytane wiersze oraz informacje o przewinięciach.

## Testy

```
dotnet test
```

## Wydania

Wypchnięcie tagu w postaci `vX.Y.Z` uruchamia testy, buduje program i publikuje wydanie z plikiem ZIP oraz sumą SHA-256:

```
git tag v1.0.0
git push origin v1.0.0
```

Tag z dopiskiem, na przykład `v1.0.0-beta.1`, tworzy wersję wstępną. Ręczne uruchomienie workflow **Release** tylko buduje paczkę, bez publikowania.

## Struktura projektu

- `src/QuickReader.Core`: układ wierszy, podział na grupy słów, tempo, dopasowanie tekstu po przewinięciu oraz profile i format pliku ustawień
- `src/QuickReader.App`: aplikacja WPF, czyli zaznaczanie, OCR, nakładka, przewijanie, skróty i okno ustawień
- `tests/QuickReader.Core.Tests`: testy logiki z `QuickReader.Core`

## Licencja

[MIT](LICENSE)
