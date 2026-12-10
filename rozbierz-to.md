# Rozbierz to — `NotesWindow.axaml.cs`

Pierwszy błąd z fragmentu w lekcji (`new SaveFileDialog()` — klasa usunięta w Avalonii 12, kształt: *coś, czego nie ma*, ujawnia się przy budowaniu) został już omówiony na lekcji. Poniżej rozbiórka trzech pozostałych błędów oraz sprawdzenie mojego notatnika.

## Błąd 1: `System.Timers.Timer` zmienia `StatusText.Text` spoza wątku UI

- **Na czym polega:** `System.Timers.Timer` wywołuje zdarzenie `Elapsed` w wątku z puli wątków w tle, a nie w głównym wątku interfejsu. W Avalonii dotknięcie kontrolki UI (`StatusText.Text = "Zapisano"`) z innego wątku rzuca wyjątek `InvalidOperationException` (odwołanie z niewłaściwego wątku). W Avalonii do takich rzeczy trzeba użyć `DispatcherTimer` albo przerzucić zmianę na wątek UI przez `Dispatcher.UIThread.Post(...)`. (Na marginesie: ten timer w ogóle niczego nie zapisuje, tylko wpisuje tekst „Zapisano”.)
- **Kształt halucynacji:** Coś, co istnieje, użyte źle.
- **Kiedy się ujawni:** Przy uruchomieniu (w trakcie działania) — dokładniej dopiero po 60 sekundach (`60000` ms), gdy pierwszy raz odpali się `Elapsed`. Samo `dotnet build` przechodzi bez błędu.
- **Czym bym to sprawdził:** Uruchamiając aplikację i czekając minutę (albo skracając na próbę interwał do 1000 ms), oraz zaglądając do dokumentacji Avalonii o wątku UI (`Dispatcher` / `DispatcherTimer`).
- **Mój notatnik:** Mój notatnik nie ma tego błędu — sprawdziłem to przeszukując wszystkie pliki `.cs` pod kątem `Timer`, `Thread` i `Task` (brak timerów i operacji w wątkach w tle, jedyny atrybut wątkowy to `[STAThread]` w `Program.cs`) oraz uruchamiając aplikację.

## Błąd 2: `File.WriteAllText(path, NoteBox.Text)` po cichu kasuje poprzednie notatki

- **Na czym polega:** `File.WriteAllText` przy każdym kliknięciu „Zapisz” nadpisuje cały wskazany plik tylko bieżącą treścią pola `NoteBox.Text`. Zamiast trzymać listę zapisanych notatek w jednym pliku (od najnowszej, jak w opisie notatnika z budowy 2), program przy kolejnym zapisie bez żadnego ostrzeżenia kasuje wszystkie poprzednie notatki.
- **Kształt halucynacji:** Coś, co istnieje, użyte źle.
- **Kiedy się ujawni:** Dopiero po kilku zapisach — po pierwszym zapisie plik zawiera pierwszą notatkę i wszystko wygląda dobrze, a dopiero po zapisaniu drugiej i otwarciu pliku widać, że pierwsza zniknęła.
- **Czym bym to sprawdził:** Zapisując kolejno 2–3 notatki do tego samego pliku, a potem otwierając ten plik na dysku i sprawdzając, czy poprzednie wpisy nadal tam są.
- **Mój notatnik:** Mój notatnik nie kasuje poprzednich notatek przy zapisie — sprawdziłem kod w `ViewModels/MainWindowViewModel.cs` i `Services/NoteStorage.cs` (zawsze serializuje całą kolekcję `Notes` od najnowszej do pliku tymczasowego `.tmp` i podmienia `notes.json`) oraz zawartość `%APPDATA%\Notatnik\notes.json` i testy w `notatnik.Tests/NoteStorageTests.cs`, gdzie po kilku zapisach wszystkie notatki zostają w pliku.

## Błąd 3: Komentarz `// Obsługa błędów zapisu jest w środku.` nie jest prawdą

- **Na czym polega:** Komentarz nad `SaveButton_Click` twierdzi, że metoda obsługuje błędy zapisu, ale w środku nie ma żadnego `try/catch` ani nawet sprawdzenia, czy `path` nie jest `null` (gdy użytkownik kliknie Anuluj w oknie wyboru pliku). Przy anulowaniu albo błędzie zapisu na dysk (np. brak uprawnień, zablokowany plik) poleci nieobsłużony wyjątek w metodzie `async void`.
- **Kształt halucynacji:** Zdanie o kodzie, które nie jest prawdą.
- **Kiedy się ujawni:** Kompilator nigdy tego nie wyłapie — widać to od razu przy przeczytaniu kodu, a w działaniu dopiero przy pierwszym błędzie zapisu albo kliknięciu Anuluj w oknie zapisu.
- **Czym bym to sprawdził:** Otwierając plik i czytając ciało `SaveButton_Click` (sprawdzając, czy rzeczywiście jest tam `try/catch` i obsługa `path == null`), a dodatkowo testując anulowanie zapisu lub zapis do pliku tylko do odczytu.
- **Mój notatnik:** W moim notatniku `try/catch` w `ViewModels/MainWindowViewModel.cs` istnieje, ale po dokładnym przeczytaniu metod `SaveNote` i `DeleteNote` znalazłem w nim pokrewny błąd: kolekcja `Notes` w oknie była modyfikowana (dodanie, edycja albo usunięcie notatki) jeszcze przed wywołaniem `_storage.SaveNotes(Notes)`, więc przy błędzie zapisu na dysk komunikat mówił o błędzie, ale lista na ekranie i tak się zmieniała — poprawiłem to w osobnym commicie (zapis na dysk najpierw, zmiana listy dopiero po powodzeniu, plus dwa testy na wyjątek zapisu).
