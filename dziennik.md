# Dziennik weryfikacji — Notatnik

## 2026-12-03 — budowa 2 (wpis wsteczny: co przyjąłem bez sprawdzenia)

- Sprawdzone: zapisanie przykładowych notatek z polskimi znakami i podejrzenie zawartości pliku (`notatki.md` w rundach 2–4 oraz `notes.json` w rundzie 5 i powtórce) → notatki zapisały się na dysku i były widoczne w oknie.
- Przyjęte bez sprawdzenia: nie uruchomiłem ręcznie testów z `notatnik.Tests` (`dotnet test`), tylko założyłem, że skoro agent je dopisał w rundzie 5, to na pewno przechodzą.
- Przyjęte bez sprawdzenia: po przepisaniu aplikacji na MVVM w rundzie 5 nie przeczytałem dokładnie `ViewModels/MainWindowViewModel.cs`, `ViewModelBase.cs` ani `Services/NoteStorage.cs` — uwierzyłem, że skoro okno działa, to obsługa błędów też działa dobrze (przez co przegapiłem modyfikację listy `Notes` przed zapisem na dysk).
- Przyjęte bez sprawdzenia: zaakceptowałem powrót z `notatki.md` na `%APPDATA%\Notatnik\notes.json` w rundzie 5 i ucieczki Unicode (`\u015B`, `\u0107`) bez sprawdzenia, czy to dokładnie ten sam format zapisu co w rundach 2–4.
- Nie wiadomo (na tamten moment): jak zachowuje się zapis i usuwanie, gdy plik `notes.json` jest zablokowany albo uszkodzony, i co dokładnie robią niektóre nowe elementy z rundy 5 (np. `[CallerMemberName]`).

## 2026-12-10 — weryfikacja notatnika po rozbiórce i poprawce zapisu

- Sprawdzone: `dotnet build notatnik.csproj` → 0 błędów, 0 ostrzeżeń.
- Sprawdzone: `dotnet test notatnik.Tests\notatnik.Tests.csproj` → 12/12 testów zaliczonych (w tym 2 nowe testy sprawdzające, że przy wyjątku `IOException` zapis i usuwanie nie zmieniają listy `Notes`).
- Sprawdzone: uruchomienie `dotnet run --project notatnik.csproj` → okno „Notatnik” otwiera się bez wyjątków i zamyka czysto.
- Sprawdzone: zapisanie 5 notatek po kolei (w tym z „ż” w tytule i wieloliniowej treści z polskimi znakami) i ponowne wczytanie → plik `notes.json` ma 5 wpisów, najnowszy pierwszy, bez pozostawionych plików `.tmp`, a notatka z „ż” otwiera się poprawnie w edytorze. Uwaga do zgodności z opisem: w samym pliku JSON polskie znaki zapisują się jako sekwencje Unicode (`\u017C`), a od rundy 5 aplikacja zapisuje do `%APPDATA%\Notatnik\notes.json` zamiast lokalnego `notatki.md` (zgodnie z testami z rundy 5).
- Nie wiadomo: co się stanie, gdy plik `notes.json` będzie uszkodzony (aplikacja startuje z pustą listą) i użytkownik mimo komunikatu o błędzie kliknie „Zapisz” — wtedy nowy zapis nadpisze stary uszkodzony plik bez kopii zapasowej.

## Nazwa z notatnika sprawdzona w dokumentacji

- **Nazwa:** `[CallerMemberName]` (`CallerMemberNameAttribute`, `System.Runtime.CompilerServices`), użyty w `Models/Note.cs` i `ViewModels/ViewModelBase.cs`.
- **Link:** https://learn.microsoft.com/en-us/dotnet/api/system.runtime.compilerservices.callermembernameattribute
- **Data odczytania:** 2026-12-10
- **Co robi:** Atrybut nakładany na opcjonalny parametr metody, dzięki któremu kompilator C# sam wstawia jako tekst nazwę wywołującej metody albo właściwości (przy `INotifyPropertyChanged` nie trzeba dzięki temu ręcznie wpisywać nazwy właściwości w cudzysłowie).
