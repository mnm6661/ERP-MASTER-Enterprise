using Microsoft.Data.Sqlite;

namespace ERP.Master.Data;

public sealed class DatabaseManager
{
    private readonly string _connectionString;

    public DatabaseManager(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = fullPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = false
        }.ToString();
    }

    public string ConnectionString => _connectionString;

    public async Task InitializeAsync()
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            PRAGMA journal_mode=WAL;
            PRAGMA foreign_keys=ON;
            CREATE TABLE IF NOT EXISTS Companies (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                NameEn TEXT NOT NULL,
                VatNumber TEXT NOT NULL DEFAULT '',
                Currency TEXT NOT NULL DEFAULT 'SAR'
            );
            CREATE TABLE IF NOT EXISTS Branches (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                Name TEXT NOT NULL,
                NameEn TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER REFERENCES Companies(Id),
                Username TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                DisplayName TEXT NOT NULL,
                Role TEXT NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1
            );
            CREATE TABLE IF NOT EXISTS Accounts (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                Code TEXT NOT NULL,
                Name TEXT NOT NULL,
                NameEn TEXT NOT NULL,
                NormalBalance TEXT NOT NULL,
                IsActive INTEGER NOT NULL DEFAULT 1,
                UNIQUE(CompanyId, Code)
            );
            CREATE TABLE IF NOT EXISTS JournalEntries (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                EntryDate TEXT NOT NULL,
                Reference TEXT NOT NULL,
                Description TEXT NOT NULL,
                Posted INTEGER NOT NULL DEFAULT 0,
                CreatedAt TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS JournalLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                JournalEntryId INTEGER NOT NULL REFERENCES JournalEntries(Id) ON DELETE CASCADE,
                AccountId INTEGER NOT NULL REFERENCES Accounts(Id),
                Debit TEXT NOT NULL,
                Credit TEXT NOT NULL,
                Description TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS Customers (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                Name TEXT NOT NULL,
                Phone TEXT NOT NULL DEFAULT '',
                CreditLimit TEXT NOT NULL DEFAULT '0'
            );
            CREATE TABLE IF NOT EXISTS Suppliers (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                Name TEXT NOT NULL,
                Phone TEXT NOT NULL DEFAULT ''
            );
            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                Sku TEXT NOT NULL,
                Name TEXT NOT NULL,
                NameEn TEXT NOT NULL,
                UnitPrice TEXT NOT NULL,
                Cost TEXT NOT NULL,
                ReorderLevel INTEGER NOT NULL DEFAULT 0,
                UNIQUE(CompanyId, Sku)
            );
            CREATE TABLE IF NOT EXISTS SalesInvoices (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                CustomerId INTEGER NOT NULL REFERENCES Customers(Id),
                Number TEXT NOT NULL,
                IssueDate TEXT NOT NULL,
                NetAmount TEXT NOT NULL,
                VatAmount TEXT NOT NULL,
                TotalAmount TEXT NOT NULL,
                Posted INTEGER NOT NULL DEFAULT 0,
                UNIQUE(CompanyId, Number)
            );
            CREATE TABLE IF NOT EXISTS AuditLog (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER,
                UserName TEXT NOT NULL,
                Action TEXT NOT NULL,
                Entity TEXT NOT NULL,
                EntityId TEXT,
                Details TEXT,
                CreatedAt TEXT NOT NULL
            );
            INSERT OR IGNORE INTO Companies(Id, Name, NameEn, VatNumber, Currency)
            VALUES(1, 'شركة ERP MASTER', 'ERP MASTER', '', 'SAR');
            INSERT OR IGNORE INTO Branches(Id, CompanyId, Name, NameEn)
            VALUES(1, 1, 'الفرع الرئيسي', 'Main Branch');
            """;
        await command.ExecuteNonQueryAsync();
    }

    public async Task<long> ExecuteScalarAsync(string sql, params SqliteParameter[] parameters)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        command.Parameters.AddRange(parameters);
        var result = await command.ExecuteScalarAsync();
        return result is null ? 0 : Convert.ToInt64(result);
    }

    public async Task<IReadOnlyList<CustomerRecord>> GetCustomersAsync(long companyId)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Phone, CreditLimit
            FROM Customers
            WHERE CompanyId = $companyId
            ORDER BY Name COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        await using var reader = await command.ExecuteReaderAsync();
        var customers = new List<CustomerRecord>();
        while (await reader.ReadAsync())
        {
            customers.Add(new CustomerRecord(
                reader.GetInt64(0),
                reader.GetString(1),
                reader.GetString(2),
                decimal.Parse(reader.GetString(3), System.Globalization.CultureInfo.InvariantCulture)));
        }
        return customers;
    }

    public async Task AddCustomerAsync(long companyId, string name, string phone, decimal creditLimit)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Customer name is required.", nameof(name));
        if (creditLimit < 0)
            throw new ArgumentOutOfRangeException(nameof(creditLimit), "Credit limit cannot be negative.");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        command.CommandText = """
            INSERT INTO Customers(CompanyId, Name, Phone, CreditLimit)
            VALUES($companyId, $name, $phone, $creditLimit);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$phone", phone.Trim());
        command.Parameters.AddWithValue("$creditLimit",
            creditLimit.ToString(System.Globalization.CultureInfo.InvariantCulture));
        await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }
}

public sealed record CustomerRecord(long Id, string Name, string Phone, decimal CreditLimit);
