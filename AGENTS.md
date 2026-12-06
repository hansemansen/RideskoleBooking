# Rideskolens bookingsystem

## Teknologi og arbejdsgang

- Brug C# og ASP.NET Core Razor Pages på .NET 10 LTS med HTML og CSS. Tilføj JavaScript, når en konkret interaktion kræver det.
- Brug Entity Framework Core med SQLite til data og ASP.NET Core Identity med individuelle konti til login. Hvis Visual Studio-skabelonen starter med LocalDB, så skift til SQLite, når databasen sættes op.
- Arbejd én afgrænset opgave ad gangen. Brug fiktive ryttere og heste i eksempler og tests. Hold rigtige kontaktoplysninger og adgangskoder ude af kode og Git.
- Kør build og relevante tests. Fortæl kort på dansk, hvad der er ændret, og hvordan Kenneth selv kan afprøve det i Visual Studio og browseren uden at bruge terminalen.

## Version 1

- Rideskolen har åbent alle ugens dage kl. 15–20. Vis fem kolonner for timer med start kl. 15, 16, 17, 18 og 19. Vis hestene som rækker og rytterens navn i feltet.
- Åbn på dagens danske dato. Giv brugeren knapper til at gå én dag tilbage eller frem, også til tidligere datoer. Vis datoen tydeligt. Placér hestelogoet øverst til venstre sammen med rideskolens navn. Brug et roligt layout med tydelige felter og en Admin-knap.
- Alle kan læse skemaet uden login. Kræv medarbejderlogin på serveren for Admin og alle ændringer. Slå selvregistrering fra. Vis kun rytteres telefonnumre i Admin.
- I Admin kan medarbejderen oprette heste og ryttere. Registrér rytterens navn og telefonnummer. Gør det muligt at oprette og afslutte faste bookinger.

## Bookingregler

- En fast booking knytter én rytter til én hest på en ugedag og et klokkeslæt. Bookingen gælder fra sin startdato. Når den afsluttes fra en valgt dato, er den dato den første, hvor bookingen ikke længere gælder. Bevar bookinger og registrerede ændringer på tidligere datoer.
- Ved klik på et felt kan en medarbejder registrere afbud, vælge en eksisterende rytter som erstatning eller gendanne den faste booking. Gem afbud og erstatningsryttere som ændringer for den valgte dato. Uden en ændring vises den faste rytter, hvis der er en. Ved afbud er feltet tomt. Ved erstatning vises den nye rytter. Gendannelse fjerner ændringen for den dato.
- Afvis både to ryttere på samme hest og én rytter på to heste på samme dato og klokkeslæt. Kontrollér konflikter på serveren for overlappende faste bookinger, ændringer på en dato og gendannelse. Kontrollér og gem samlet, så samtidige ændringer ikke kan skabe en dobbeltbooking. Vis en konkret besked om konflikten, og gem først, når bookingen kan lade sig gøre.

## Byggerækkefølge

1. Byg dagskemaet med fiktive ugebookinger og datoknapper. Vis fx Pia på Stjerne tirsdag kl. 15.
2. Sæt SQLite og login op. Byg Admin, og lad dagskemaet læse de faste bookinger fra databasen.
3. Byg afbud, erstatning og gendannelse i skemaet. Afprøv, at en ændring på én tirsdag ikke rammer næste tirsdag, at afslutning af en fast booking bevarer tidligere datoer, og at begge former for dobbeltbooking afvises.
