# Küstencode Werkbank — Projektkonventionen

## Architektur-Überblick

Blazor Server Monorepo mit mehreren eigenständigen Modulen. Jedes Modul läuft als eigener Docker-Container mit eigenem PostgreSQL-Schema.

```
src/
  Core/                          # Shared models, interfaces (Company, Customer, etc.)
  Kuestencode.Shared.Contracts/  # API-DTOs zwischen Modulen
  Kuestencode.Shared.ApiClients/ # Typed HTTP clients für Modul-zu-Modul-Kommunikation
  Kuestencode.Shared.UI/         # Shared Blazor-Komponenten
  Modules/
    Acta/       # Projektmanagement
    Faktura/    # Rechnungsstellung (Blazor Server)
    Offerte/    # Angebote
    Rapport/    # Stundenzettel
    Recepta/    # Belegverwaltung
    Saldo/      # Finanzen
```

## Modul-Struktur (Referenz: Recepta, Offerte, Acta)

Neue Module folgen diesem Schichtaufbau:

```
Modules/MeinModul/
  Kuestencode.MeinModul.Domain/        # Entities, Enums, DTOs
    Entities/
    Enums/
    Dtos/
  Kuestencode.MeinModul.Data/          # EF Core DbContext, Repositories, Migrations
    Migrations/
    Repositories/
    MeinModulDbContext.cs
    MeinModulDbContextFactory.cs
  Kuestencode.MeinModul/               # API (Controller) + Services
    Controllers/
    Services/
      Interfaces/
      Implementation/
    ProgramApi.cs
    MeinModulModule.cs
```

Jedes Modul hat sein **eigenes PostgreSQL-Schema** (kein schema-übergreifendes JOIN).  
Cross-Modul-Kommunikation erfolgt **ausschließlich über HTTP** via `Kuestencode.Shared.ApiClients`.

## Datenbank-Migrationen — ZWINGEND

Bei jeder neuen Migration MÜSSEN zwei Dateien erstellt werden:

1. `YYYYMMDDHHMMSS_BeschreibenderName.cs` — die eigentliche Migration (Up/Down)
2. `YYYYMMDDHHMMSS_BeschreibenderName.Designer.cs` — der Snapshot mit `[DbContext]`- und `[Migration]`-Attribut

**Ohne `.Designer.cs` erkennt EF Core die Migration nicht und wendet sie nicht an.**

Das Muster für die Designer-Datei:
```csharp
[DbContext(typeof(MeinModulDbContext))]
[Migration("YYYYMMDDHHMMSS_BeschreibenderName")]
partial class BeschreibenderName
{
    protected override void BuildTargetModel(ModelBuilder modelBuilder) { ... }
}
```

Außerdem muss `MeinModulDbContextModelSnapshot.cs` nach jeder Migration aktualisiert werden.

Migrationen in diesem Projekt verwenden **raw SQL** statt EF-scaffolding:
```csharp
migrationBuilder.Sql(@"
    ALTER TABLE schema.""Tabelle""
    ADD COLUMN IF NOT EXISTS ""NeuesSpalte"" typ NOT NULL DEFAULT wert;
");
```

## Clean Code

- Keine Kommentare die das WAS erklären — nur das WARUM wenn nicht offensichtlich
- Keine `_var`-Präfixe für ungenutzte Parameter; ungenutzte Elemente vollständig entfernen
- Keine Backwards-Compatibility-Shims für entfernte Funktionalität
- Keine defensive Fehlerbehandlung für Szenarien die nicht eintreten können
- Validierung nur an Systemgrenzen (User-Input, externe APIs)
- Keine Abstraktionen über tatsächlichen Bedarf hinaus
- KISS = Keep it simple, stupid!
- DRY = Don't Repeat Yourself!
- SOLID 
  - S – Single Responsibility Principle (SRP): Eine Klasse sollte nur einen einzigen Grund zur Änderung haben; sie übernimmt genau eine Aufgabe.
  - O – Open/Closed Principle (OCP): Software-Module sollten offen für Erweiterungen, aber geschlossen für Modifikationen sein.
  - L – Liskov Substitution Principle (LSP): Objekte abgeleiteter Klassen müssen sich so verhalten, dass sie ihre Basisklassen ohne Fehler ersetzen können.
  - I – Interface Segregation Principle (ISP): Viele spezifische Schnittstellen sind besser als eine einzige, allgemeine Mega-Schnittstelle.
  - D – Dependency Inversion Principle (DIP): Module sollten von Abstraktionen abhängen, nicht von konkreten Implementierungen

## UI — MudBlazor

- Komponente mit generischem Typ immer `T="..."` angeben wenn `ValueChanged` mit Methodengruppe verwendet wird (sonst CS1503-Fehler)
- `@bind-Value` mit `:after` für Callbacks die Recalculation auslösen

## Lokalisierung (UI-Texte und Belege)

- Oberfläche Deutsch/Englisch per Culture-Cookie (`LanguageSwitcher` in der App-Leiste). Das Cookie ist nur Zwischenspeicher: Die Wahl liegt in der Host-DB (`TeamMember.UiLanguage`, sonst `WerkbankSettings.UiLanguage` aus dem Setup); fehlt das Cookie, stellt `UiLanguageMiddleware` es wieder her, und jeder Login setzt es neu (persönliche Sprache, sonst die der Installation).
- Sichtbare Texte in Razor-Komponenten laufen über `L["Deutscher Text"]` (in allen `_Imports.razor` injiziert). Der deutsche Text ist der Schlüssel.
- Neue Texte in `src/Shared.UI/Localization/Strings.en.resx` übersetzen, sonst schlägt `StringsResourceTests` fehl.
- Platzhalter statt Verkettung: `L["Rechnung {0} wurde versendet.", nr]`. Keine deutschen Wortteile (Pluralendungen, Partizipien) als Argumente, sondern ganze Sätze als Schlüssel.
- Resx-Schlüssel sind nicht case-sensitiv: Zwei Schlüssel, die sich nur in Groß-/Kleinschreibung unterscheiden, sind nicht möglich.
- Lautet ein deutscher Text gleich, braucht aber verschiedene Übersetzungen (Einzahl/Mehrzahl, nur Groß-/Kleinschreibung), bekommt eine Bedeutung einen eigenen Schlüssel (z. B. `"Mitarbeiter (Mehrzahl)"`) und ihren deutschen Text in `Strings.resx` (neutrale Ressource).
- Fachliche Meldungen aus Services (Locatio): `throw new Validierungsfehler("Deutscher Text {0}.", arg)` bzw. `new Meldung(...)`; die Oberfläche übersetzt mit `L.Uebersetze(...)`. Die Exception-Message bleibt deutsch (Logs/API).
- In `object`-Senken (`Dictionary<string, object>`, nicht-generische `DialogParameters`) `L[...].Value` übergeben.
- DataAnnotations: `ErrorMessageResourceType = typeof(ValidationMessages)` statt `ErrorMessage = "..."`, Übersetzung in `src/Core/Localization/ValidationMessages.en.resx`.

Belege an Kunden (PDF, E-Mail, XRechnung-Hinweise) folgen der **Belegsprache des Kunden** (`Customer.DocumentLanguage`), nicht der Oberflächensprache:

- Texte über `DocumentLocalizer.For(language)` – lokal `t`/`_t`, als Member `DocumentText`; Schlüssel ist der deutsche Text, Übersetzung in `src/Core/Localization/DocumentLocalizer.en.resx` (sonst schlägt `DocumentLocalizerTests` fehl).
- Datum und Betrag immer über `t.Date(...)`/`t.Money(...)` statt `"dd.MM.yyyy"`/`de-DE` (Englisch = `en-IE`: `€1,234.56`, `31/12/2026`).
- Frei einstellbare Belegtexte haben eine englische Fassung (`...En`-Felder); Auswahl mit `t.Choose(deutsch, englisch)`, leer = eingebauter englischer Standardtext.
- Exporte für Steuerberatung/Finanzamt (DATEV, CSV, EÜR, Saldo-Berichte) bleiben deutsch.
- Host-DTOs ↔ Core-Modelle nur über `HostDtoMappings` (`Shared.ApiClients`): Fehlt beim Zurückschreiben der Firma ein Feld, geht es im Host verloren.

## Steuerlogik (Faktura-Modul)

Dreistufige Priorität für MwSt:
1. `company.IsKleinunternehmer` → §19 UStG, 0 %
2. `invoice.IsReverseCharge` → §13b UStG, 0 %
3. Sonst → 19 %

## Docker / Entwicklungsumgebung

- PostgreSQL-Volume: `./data/postgres` (bind mount)
- Bei Permission-Problemen: `sudo chown -R 999:999 /mnt/c/Repos/Prokas/Werkbank/data/postgres`
- Alle Module haben `APPLY_MIGRATIONS=true` — Migrationen laufen automatisch beim Container-Start

## Versionierung

- Es muss die ./VERSION Datei angepasst werden.
- Entscheide selbst ob major/minor/patch
- Format ist immer `modul=version` (Gleichheitszeichen ist reines Trennzeichen, kein Änderungs-Flag)
- Ob ein Modul neu gebaut und gepusht wird, entscheidet die CI-Pipeline automatisch: Sie prüft vor dem Build, ob die in VERSION eingetragene Version für das Modul bereits als Image-Tag auf ghcr.io existiert. Existiert der Tag schon, wird das Modul übersprungen; sonst wird gebaut. Ein manuelles Markieren veränderter Module ist nicht mehr nötig und nicht mehr vorgesehen.

## Build

Nach jeder Programmieraufgabe ist die gesamte Projektmappe zu bauen. 
Das Buildergebnis ist auszugeben.
Bei Warnings ist der Schweregrad der Warning auszugeben und eine Analyse, wie diese Warning zu beheben wäre. 
Bei Errors ist eine Analyse auszugeben, wie es zu diesem Fehler kommen konnte. Der Fehler ist DANACH zu beheben. 

## Unittests

Es ist eine Code Coverage von 80% zu erreichen. 
Nach jeder Programmieraufgabe sind zu den geschriebenen Codezeilen, sofern sinnvoll, Unittests zu schreiben. 
Nach jeder Programmieraufgabe sollen diese Unittests ausgeführt und die Ergebnisse zu analysieren sein. Etwaige Fehler gilt es zu analysieren, zu diskutieren und DANACH zu beheben.  

## Zusammenfassung

- nach Abschluss jeder Programmieraufgabe ist folgende Ausgabe zu leisten: 
  - veränderte Module
    - darin veränderte Klassen
      - darin veränderte Funktionen
    - aktuelle Version
  - Clean Code Analyse
  - Build Ergebnis
    - Bei Warnungen eine kurze Analyse der Warnung mit Einschätzung, wie schwerwiegend dieser ist. 
    - Bei Errors ist der Fehler auszugeben, eine Analyse auszugeben und der Fehler DANACH zu beheben.
  - Testergebnisse
    - Code Coverage