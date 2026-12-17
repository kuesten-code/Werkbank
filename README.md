# Küstencode Werkbank

**Open-Source-Büro- und Buchhaltungssoftware für deutsche Kleinunternehmer, Freiberufler und Handwerker – self-hosted, modular und ohne Abo.**

Angebote, Rechnungen und E-Rechnungen (XRechnung, ZUGFeRD), Zeiterfassung, Projektverwaltung, Belegerfassung per OCR, EÜR und DATEV-Export – auf dem eigenen Server statt in der Cloud.

- **Produktseite & Screenshots:** [kuesten-code.de/werkbank](https://kuesten-code.de/werkbank/)
- **Architektur & Module im Detail:** [kuesten-code.de/werkbank/architektur](https://kuesten-code.de/werkbank/architektur/)
- **Devlog:** [kuesten-code.de/devlog-werkbank.html](https://kuesten-code.de/devlog-werkbank.html)
- **Einrichtung & Support:** [Werkbank einrichten lassen](https://kuesten-code.de/werkbank/)
- **Lizenz:** [MIT](LICENSE)

## Warum Werkbank?

- **Deutsches Steuer- und Rechtsumfeld:** E-Rechnungen nach EN 16931 (XRechnung & ZUGFeRD), Kleinunternehmerregelung nach § 19 UStG, Reverse Charge nach § 13b UStG, EÜR nach § 4 Abs. 3 EStG, DATEV-Buchungsstapel (EXTF, SKR03/SKR04)
- **Modular:** Jedes Modul ist ein eigener Docker-Container – installiert wird nur, was gebraucht wird
- **Volle Datenhoheit:** Eigene PostgreSQL-Datenbank auf Server, VPS, NAS oder Homeserver – keine Cloud-Pflicht
- **Kostenlos:** Open Source unter MIT-Lizenz, kein Abo, keine Nutzerlizenzen
- **Deutsch & Englisch:** Oberfläche per Klick umschaltbar; Rechnungen, Angebote, Tätigkeitsnachweise und E-Mails gehen je Kunde auf Deutsch oder Englisch raus – Exporte für Steuerberatung und Finanzamt bleiben deutsch


## Was ist Werkbank?

Werkbank ist **kein CRM** – es gibt keine Vertriebspipeline und kein Lead-Management. Stattdessen deckt es den kompletten kaufmännischen Alltag eines Kleinunternehmens ab: Angebote schreiben, Rechnungen stellen, Zeiten erfassen, Projekte steuern, Eingangsrechnungen verarbeiten und die Buchhaltung (EÜR, DATEV) führen.

**Was „modular" konkret bedeutet:** Jedes Modul läuft als eigenständiger Docker-Container mit eigenem Datenbank-Schema. Man installiert nur die Module, die man tatsächlich braucht – z.B. nur Faktura, ohne Rapport oder Saldo. Der Host erkennt per Health-Check automatisch, welche Module laufen, und zeigt in Navigation und Dashboard nur die verfügbaren Module an. Cross-Modul-Funktionen (z.B. Zeiten aus Rapport an eine Rechnung in Faktura anhängen) laufen über definierte HTTP-Schnittstellen, nicht über direkten Datenbankzugriff zwischen Modulen.

**Warum self-hosted:**
- Läuft komplett auf eigener Hardware (NAS, Homeserver, eigener Server) – keine Cloud-Pflicht, kein Abo
- Volle Datenhoheit, insbesondere relevant für DSGVO-sensible Geschäftsdaten
- Open Source (MIT-Lizenz), Docker-basiert, in .NET/Blazor entwickelt
- Fokus auf deutsche Anforderungen: E-Rechnung (XRechnung/ZUGFeRD), EÜR nach § 4 Abs. 3 EStG, DATEV-Export

## Module

### Faktura

Rechnungsprogramm mit Fokus auf saubere Fakturierung und E-Rechnungen.

**Features:**
- Rechnungen erstellen, verwalten und verfolgen (Entwurf, Versendet, Bezahlt, Überfällig)
- PDF-Rechnungen mit anpassbaren Layouts
- E-Rechnungen nach EN16931-Standard (XRechnung, ZUGFeRD)
- GiroCode-QR-Codes für SEPA-Überweisungen
- Kundenverwaltung mit Adressdaten
- E-Mail-Versand mit konfigurierbaren Templates
- Dashboard mit Übersicht offener und überfälliger Rechnungen
- Anzahlungsrechnungen und Abschlagsrechnungen

### Offerte

Angebotserstellung und -verwaltung für professionelle Kundenakquise.

**Features:**
- Angebote erstellen, bearbeiten und verwalten
- Flexibler Statusworkflow (Entwurf → Versendet → Angenommen/Abgelehnt)
- PDF-Angebote mit anpassbaren Layouts und Farbschemata
- E-Mail-Versand mit konfigurierbaren HTML-Templates (Klar, Strukturiert, Betont)
- Gültigkeitsdatum-Tracking
- Angebot direkt in Rechnung umwandeln (Faktura-Integration)

### Rapport

Zeiterfassung und Tätigkeitsdokumentation für projektbasiertes Arbeiten.

**Features:**
- Timer-basierte Zeiterfassung mit Kunden- und Projektzuordnung
- Manuelle Zeiteinträge erstellen und bearbeiten
- Tätigkeitsnachweise als PDF und CSV exportieren
- Einstellungen mit Live-Vorschau für PDF-Layout
- Integration mit Faktura (Tätigkeiten an Rechnungen anhängen)

### Acta

Projektverwaltung und Aufgabenmanagement für strukturiertes Arbeiten.

**Features:**
- Projekte erstellen, bearbeiten und verwalten
- Statusworkflow mit State Machine (Entwurf → Aktiv → Pausiert → Abgeschlossen → Archiviert)
- Aufgabenverwaltung pro Projekt mit Sortierung und Zuweisung
- Automatische Projektnummern-Vergabe (P-YYYY-NNNN)
- Budget-Tracking und Fortschrittsanzeige
- Cross-Modul-Integration mit Rapport (Zeiterfassung auf Projekte buchen)

### Recepta

Eingangsrechnungsverwaltung mit intelligenter Dokumenterkennung.

**Features:**
- Eingangsrechnungen erfassen, verwalten und verfolgen (Entwurf, Gebucht, Bezahlt)
- XRechnung/ZUGFeRD-Import (XML und ZUGFeRD-PDF) mit 100% strukturierter Datenübernahme
- OCR-Texterkennung mit selbstlernendem Musterabgleich pro Lieferant
- 3-Phasen-Scan-Workflow: Upload → Analyse → Formular
- Lieferantenverwaltung mit USt-ID, IBAN und automatischem Matching
- Dateianhänge mit Vorschau (PDF, JPG, PNG)
- Kategorisierung (Material, Fremdleistung, Büro, Reise, Sonstig)
- Cross-Modul-Integration mit Acta (Belege auf Projekte buchen, Kostenauswertung)

### Saldo

Finanzbuchhaltung mit Einnahmen-Überschuss-Rechnung (EÜR) und DATEV-Export.

**Features:**
- EÜR nach § 4 Abs. 3 EStG (Zufluss-/Abflussprinzip nach Zahlungsdatum)
- Dashboard mit Einnahmen, Ausgaben und Gewinn für beliebige Zeiträume
- Buchungsübersicht mit USt-Aufschlüsselung
- Kategorie-Mapping: Recepta-Kategorien auf DATEV-Konten (SKR03/SKR04), individuell überschreibbar
- DATEV-Export: Buchungsstapel im EXTF-Format (Windows-1252, BU-Schlüssel)
- Belege-ZIP-Export: PDFs aus Faktura und Recepta gesammelt
- PDF-Report: EÜR-Bericht mit Deckblatt, Zusammenfassung und Detailtabellen
- Integration mit Faktura (Einnahmen), Recepta (Ausgaben) und Locatio (Vermietung)

### Locatio

Verwaltung von Einkünften aus Vermietung und Verpachtung.

**Features:**
- Gebäude und Mieteinheiten verwalten
- Mieteingänge und Kosten mit eigenen Kategorien erfassen
- Darlehen mit Zahlungsverlauf (Zins- und Tilgungsanteile)
- AfA auf Basis der Anschaffungsdaten
- Nebenkostenabrechnung und Übergabeprotokolle
- Veräußerungsgewinn bei Verkauf einer Immobilie
- Übergabe an Saldo für die steuerliche Auswertung

## Technologie-Stack

| Bereich | Technologie |
|---------|-------------|
| Framework | .NET 9, Blazor Server |
| UI | MudBlazor 8.0 (Material Design) |
| Datenbank | PostgreSQL 16, Entity Framework Core 9 |
| PDF | QuestPDF (inkl. ZUGFeRD), ZUGFeRD-csharp (Recepta) |
| E-Mail | MailKit, MimeKit |
| Container | Docker, Docker Compose |

## Installation

Küstencode Werkbank wird als Docker-Compose-Stack betrieben (z.B. auf einem NAS oder Server im eigenen Netzwerk).

### Voraussetzungen

- Docker
- Docker Compose

### Ausprobieren (aus dem Quellcode)

```bash
git clone https://github.com/kuesten-code/werkbank.git
cd werkbank
docker compose up -d
```

Dieser Stack baut die Module lokal und nutzt Entwicklungs-Defaults – nicht für den Produktivbetrieb geeignet.

Die Anwendung ist dann erreichbar unter:
- **Host/Übersicht:** http://localhost:8080
- **Faktura:** http://localhost:8080/faktura
- **Offerte:** http://localhost:8080/offerte
- **Rapport:** http://localhost:8080/rapport
- **Acta:** http://localhost:8080/acta
- **Recepta:** http://localhost:8080/recepta
- **Saldo:** http://localhost:8080/saldo
- **Locatio:** http://localhost:8080/locatio

### Produktivbetrieb

Für Produktionsumgebungen liegt ein fertiger Stack (Inhalt von [Installation/](Installation/)) im aktuellen [Release](https://github.com/kuesten-code/werkbank/releases/latest):

```bash
cp .env.example .env   # POSTGRES_PASSWORD setzen
./setup.sh             # Windows: setup.ps1 – erzeugt JWT_SECRET und startet den Stack
```

Konfiguration, Updates und Backups: [Installation/README.md](Installation/README.md)

## Selbst hosten oder einrichten lassen?

- **Selbst hosten (0 €):** Freie Nutzung unter MIT-Lizenz auf eigener Infrastruktur.
- **Einrichten lassen:** Installation auf deinem Server oder VPS, Einrichtung von Firmendaten, Briefpapier und Kontenrahmen sowie persönliche Einweisung – optional mit Wartungsvertrag. Mehr unter [kuesten-code.de/werkbank](https://kuesten-code.de/werkbank/).

## Entwicklung

### Lokale Entwicklungsumgebung

```bash
# PostgreSQL starten
docker compose up -d postgres

# Host-Anwendung starten
cd src/Host
dotnet run
```

### Projektstruktur

```
src/
├── Core/                    # Gemeinsame Models, Interfaces, Validierung
├── Shared.UI/               # Wiederverwendbare Blazor-Komponenten
├── Host/                    # Hauptanwendung mit Dashboard und Kundenverwaltung
├── Modules/
│   ├── Faktura/             # Rechnungsmodul
│   ├── Offerte/             # Angebotsmodul
│   ├── Rapport/             # Zeiterfassungsmodul
│   ├── Acta/                # Projektverwaltungsmodul
│   ├── Recepta/             # Eingangsrechnungsmodul
│   ├── Saldo/               # EÜR und DATEV-Export
│   └── Locatio/             # Vermietung und Verpachtung
├── Kuestencode.Shared.Contracts/    # DTOs für Modul-Kommunikation
└── Kuestencode.Shared.ApiClients/   # HTTP-Clients für API-Aufrufe
```

## Architektur

Küstencode Werkbank folgt einer modularen Microservice-Architektur:

- **Host** agiert als zentrales Gateway mit Reverse-Proxy (Yarp)
- **Module** laufen als eigenständige Services mit eigenen Datenbank-Schemas – jedes Modul einzeln startbar/abschaltbar, unabhängig von den anderen
- **Erkennung** der laufenden Module durch den Host per Health-Check, keine feste Konfiguration nötig
- **Kommunikation** erfolgt über REST-APIs und geteilte Contracts
- **Deployment** Als Container (Produktion)

Detaillierte Dokumentation: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md)

## Lizenz

MIT License – Copyright 2026 Kevin Schulze

## English Summary

**Küstencode Werkbank** is a modular, self-hosted open-source suite for invoicing, quotes, time tracking, project management, receipt OCR and bookkeeping, tailored to German freelancers and small businesses. It is built with .NET 9, Blazor Server, PostgreSQL and Docker and supports XRechnung and ZUGFeRD e-invoices (EN 16931), the German small-business rule (§ 19 UStG), cash-basis accounting (EÜR) and DATEV exports. Each module runs in its own container and can be enabled or disabled independently.
