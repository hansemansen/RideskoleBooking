# Rideskolen

Rideskolen er en webapp til at holde styr på faste ridetider, afbud og enkelttimer. Alle kan se dagskemaet. En administrator kan ændre en enkelt time direkte i skemaet uden at ændre resten af ugens eller næste uges bookinger.

Dagskemaet åbner på dagens danske dato. Hver hest har sin egen række med fem timer fra kl. 15 til 20 alle ugens dage. Brug pilene til at se tidligere eller kommende dage.

| Felt i skemaet | Hvad administratoren kan gøre |
| --- | --- |
| Grøn fast tid | Registrere afbud for den valgte dato |
| Ledig tid | Booke en enkelttime til en eksisterende rytter |
| Ledig tid med afbud | Booke en enkelttime eller fortryde afbuddet |
| Blå enkelttime | Slette enkelttimen |

Rytternes navne er synlige i det offentlige skema. Kun administratorer kan se afbudsmarkeringer. Telefonnumre vises kun i Admin.

## Kom i gang i Visual Studio

Du skal bruge .NET 10 SDK og en version af Visual Studio med understøttelse af .NET 10 og arbejdsbelastningen **ASP.NET and web development**.

1. Klon projektet, og åbn [HorseBooking.slnx](HorseBooking.slnx).
2. Vælg startprofilen **https**, og tryk **F5**. Accepter eventuelt det lokale udviklingscertifikat.
3. Åbn [dagskemaet](https://localhost:7055/), hvis browseren ikke åbner automatisk. Ved første start opretter appen en lokal SQLite-database. Et tomt skema er forventet.
4. Åbn [Opret administrator](https://localhost:7055/Identity/Account/SetupAdmin). Vælg et brugernavn og en adgangskode på mindst 12 tegn. Log ind med den nye konto.
5. Gå til **Admin**, opret heste og ryttere, og opret derefter en fast booking. Gå tilbage til dagskemaet, og vælg en dato, hvor bookingen gælder.

Brug den adresse, Visual Studio åbner, hvis du har ændret porten. Siden til den første administrator er kun tilgængelig fra den lokale computer i udviklingsmiljøet, så længe der endnu ikke er en administrator. Offentlig selvregistrering er slået fra.

## Prøv et afbud

Opret en fast tid til Pia på Stjerne hver tirsdag kl. 15. Opret også rytteren Noah og hesten Måne. Brug fiktive kontaktoplysninger til afprøvning.

1. Vælg en tirsdag, og klik på Pia for at registrere afbud.
2. Klik på det ledige felt, og book Noah til en enkelttime.
3. Slet Noahs enkelttime. Feltet er stadig ledigt, fordi Pias afbud er gemt separat.
4. Book Pia på Måne i samme time. Prøv at fortryde afbuddet på Stjerne. Skemaet afviser ændringen, fordi Pia er optaget.
5. Slet Pias enkelttime på Måne, og fortryd afbuddet på Stjerne. Pia står nu på sin faste tid igen.

Vælg næste tirsdag for at se, at den faste booking er uændret. Hvis du afslutter en fast booking i Admin, er slutdatoen den første dato, hvor bookingen ikke længere gælder.

## Sådan hænger koden sammen

Projektet bruger C# og ASP.NET Core Razor Pages på .NET 10. ASP.NET Core Identity håndterer login og administratorrollen. Entity Framework Core gemmer data i SQLite.

| Fil | Ansvar |
| --- | --- |
| [Program.cs](HorseBooking/Program.cs) | Konfigurerer login og opdaterer databasen ved opstart |
| [Index.cshtml](HorseBooking/Pages/Index.cshtml) og [Index.cshtml.cs](HorseBooking/Pages/Index.cshtml.cs) | Viser dagskemaet og kontrollerer administratoradgang ved ændringer |
| [FixedBookingService.cs](HorseBooking/Data/FixedBookingService.cs) | Opretter og afslutter ugentlige bookinger |
| [DayBookingService.cs](HorseBooking/Data/DayBookingService.cs) | Håndterer afbud, enkelttimer og fortrydelse på en bestemt dato |
| [ApplicationDbContext.cs](HorseBooking/Data/ApplicationDbContext.cs) | Definerer relationer, indeks og databaseregler |

Serveren kontrollerer både hesten og rytteren for dobbeltbooking. Kontrol og gemning sker i samme transaktion, så samtidige ændringer ikke kan reservere samme tid to gange.

Databasen ligger som standard i `HorseBooking/Data/rideskolen.db`. Databasefilen og journalfilerne er udeladt fra Git. [Migrationerne](HorseBooking/Data/Migrations) følger med kildekoden, så en ny installation kan oprette tabellerne lokalt.

## Automatiske tests

[Testprojektet](HorseBooking/Tests/HorseBooking.Tests.csproj) bruger xUnit og separate, midlertidige SQLite-databaser. Testene dækker blandt andet datoer, historik, migrationer, afbud og samtidige bookinger.

Testprojektet er ikke med i løsningen som standard. I Visual Studio kan du højreklikke på løsningen, vælge **Add → Existing Project**, åbne `HorseBooking/Tests/HorseBooking.Tests.csproj` og vælge **Test → Run All Tests**.

Du kan også køre følgende fra repositoryets rod med .NET SDK.

```sh
dotnet build HorseBooking.slnx
dotnet test HorseBooking/Tests/HorseBooking.Tests.csproj
```
