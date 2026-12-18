# Rideskolens bookingsystem

## Teknologi og arbejdsgang

- Brug C# og ASP.NET Core Razor Pages på .NET 10 LTS med HTML og CSS. Tilføj JavaScript, når en konkret interaktion kræver det.
- Brug Entity Framework Core med SQLite til data og ASP.NET Core Identity med individuelle konti til login. Hvis Visual Studio-skabelonen starter med LocalDB, så skift til SQLite, når databasen sættes op.
- Arbejd én afgrænset opgave ad gangen. Brug fiktive ryttere og heste i eksempler og tests. Hold rigtige kontaktoplysninger og adgangskoder ude af kode og Git.
- Kør build og relevante tests. Fortæl kort på dansk, hvad der er ændret, og hvordan Kenneth selv kan afprøve det i Visual Studio og browseren uden at bruge terminalen.

## Version 1

- Rideskolen har åbent alle ugens dage kl. 15–20. Vis fem kolonner for timer med start kl. 15, 16, 17, 18 og 19. Vis hestene som rækker og rytterens navn i feltet.
- Åbn på dagens danske dato. Giv brugeren knapper til at gå én dag tilbage eller frem, også til tidligere datoer. Vis datoen tydeligt. Placér hestelogoet øverst til venstre sammen med rideskolens navn. Brug et roligt layout med tydelige felter og en Admin-knap.
- Alle kan læse skemaet uden login. Kræv administratorrollen på serveren for Admin og alle ændringer. Slå selvregistrering fra. Vis kun rytteres telefonnumre i Admin.
- I Admin kan medarbejderen oprette heste og ryttere. Registrér rytterens navn og telefonnummer. Gør det muligt at oprette og afslutte faste bookinger.

## Bookingregler

- En fast booking knytter én rytter til én hest på en ugedag og et klokkeslæt. Bookingen gælder fra sin startdato. Når den afsluttes fra en valgt dato, er den dato den første, hvor bookingen ikke længere gælder. Bevar bookinger og registrerede ændringer på tidligere datoer.
- Kun administratorer kan klikke på skemafelter. Brug en lille modal over dagskemaet, og behold datoen efter hver handling. Andre besøgende har læseadgang. Markér enkelttimer med en diskret anden baggrund og vis kun afbudsstatus til administratorer.
- Registrér afbud for én forekomst af en fast booking. Hesten og rytteren er begge ledige i denne time. Bevar den faste booking og alle andre datoer.
- En enkelttime med en eksisterende rytter kan oprettes i ethvert ledigt felt, også efter afbud. Gem den separat. Sletning efterlader et eventuelt afbud, indtil det aktivt fortrydes.
- Fortryd kun afbud, når både hesten og den oprindelige rytter er ledige. Kontrollér både hest og rytter på tværs af faste bookinger og enkelttimer, også ved oprettelse af faste bookinger. Kontrollér og gem samlet på serveren, så samtidige ændringer ikke skaber dobbeltbookinger. Vis konkrete fejlbeskeder.
## Byggerækkefølge

1. Byg dagskemaet med fiktive ugebookinger og datoknapper. Vis fx Pia på Stjerne tirsdag kl. 15.
2. Sæt SQLite og login op. Byg Admin, og lad dagskemaet læse de faste bookinger fra databasen.
3. Byg afbud, enkelttimer, sletning og fortrydelse direkte i skemaet. Brug en separat testdatabase. Test datoafgrænsning, historik, begge konflikttyper, genbooking efter afbud og samtidige ændringer.
