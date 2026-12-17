# ERP MASTER - ENTERPRISE EDITION

Native Arabic-first Windows desktop accounting and ERP application built with C# and WPF.

## Solution structure

- `src/ERP.Master.Desktop` - WPF Windows desktop application shell and navigation.
- `src/ERP.Master.Core` - accounting, VAT, invoice and domain models.
- `src/ERP.Master.Data` - SQLite database initialization and persistence.
- `tests/ERP.Master.Tests` - accounting and database tests.
- `.github/workflows/build-installer.yml` - Windows build, test and installer pipeline.

## Implemented foundation

- Arabic RTL professional desktop shell based on the supplied workflow reference.
- Saudi SAR/VAT domain calculations.
- Double-entry journal validation and sales posting journal builder.
- Invoice net/VAT/total calculation.
- SQLite local database with migrations-at-startup and automatic directory creation.
- Company, branch, account, journal, customer, supplier, product and audit-log schema.
- Upgrade-safe local data under `%LOCALAPPDATA%\ERP-MASTER`.

## External work remaining

- ZATCA production enrollment and cryptographic certificates.
- Official WhatsApp Cloud API credentials and message templates.
- AI provider credentials and invoice OCR integration.
- Full operational CRUD screens for each ERP module.

No ZATCA or AI/WhatsApp integration is claimed as certified or complete until the corresponding credentials and end-to-end validation are supplied.
