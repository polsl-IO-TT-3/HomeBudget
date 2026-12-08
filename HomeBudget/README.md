# HomeBudget

Aplikacja WPF do prowadzenia budżetu domowego offline. Uruchom ją w systemie Windows poleceniem `dotnet run --project HomeBudget.csproj` z zainstalowanym środowiskiem .NET 8 Desktop Runtime.

- `Models` zawiera dane gospodarstwa, reguły cykliczności i klasę `BazaDanych` obsługującą zapis, odczyt i eksport.
- `Services` zawiera stan sesji oraz operacje wspólne dla kilku ekranów.
- `Views` zawiera strony, okna i kontrolki WPF. Pliki `.xaml` definiują widoki, a pliki `.xaml.cs` obsługują ich zdarzenia i nawigację.

Aplikacja zapisuje dane lokalnie w pliku `%LOCALAPPDATA%\HomeBudget\gospodarstwa.json`. Plik zawiera listę gospodarstw wraz z kategoriami, limitami i transakcjami. Zmiany zapisują się podczas pracy w aplikacji, a dotychczasowe pliki `gospodarstwa.json` można otworzyć bez migracji. Z pulpitu można też wyeksportować pojedyncze gospodarstwo do osobnego pliku JSON.
