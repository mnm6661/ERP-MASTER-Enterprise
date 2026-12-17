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
- Persistent customer management.
- Product catalog with opening stock and precise stock movement balances.
- Sales invoice entry with line quantities, Saudi 15% VAT calculation, stock validation, and posting.
- Sales posting creates a balanced double-entry journal and inventory/COGS movements atomically.
- Live dashboard sales, customer, and inventory valuation totals.
- SQLite local database with startup schema initialization and automatic directory creation.
- Company, branch, account, journal, customer, supplier, product and audit-log schema.
- Upgrade-safe local data under `%LOCALAPPDATA%\ERP-MASTER`.
- Manual SQLite backup and integrity-checked restore; restore first creates a safety backup.

## External work remaining

- ZATCA production enrollment and cryptographic certificates.
- Official WhatsApp Cloud API credentials and message templates.
- AI provider credentials and invoice OCR integration.
- Full operational CRUD screens for each ERP module.

Purchasing, returns, supplier management, multi-warehouse transfers, payroll, POS, and the other advanced modules remain unfinished. The application does not present sample transaction data; unfinished actions report their status instead of simulating a completed operation.

No ZATCA or AI/WhatsApp integration is claimed as certified or complete until the corresponding credentials and end-to-end validation are supplied.
