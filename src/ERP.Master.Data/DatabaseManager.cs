using Microsoft.Data.Sqlite;

namespace ERP.Master.Data;

public sealed class DatabaseManager
{
    private readonly string _connectionString;
    private readonly string _databasePath;

    public DatabaseManager(string databasePath)
    {
        var fullPath = Path.GetFullPath(databasePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        _databasePath = fullPath;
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
            CREATE TABLE IF NOT EXISTS SalesInvoiceLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceId INTEGER NOT NULL REFERENCES SalesInvoices(Id) ON DELETE CASCADE,
                ProductId INTEGER NOT NULL REFERENCES Products(Id),
                Quantity TEXT NOT NULL,
                UnitPrice TEXT NOT NULL,
                VatRate TEXT NOT NULL,
                NetAmount TEXT NOT NULL,
                VatAmount TEXT NOT NULL,
                TotalAmount TEXT NOT NULL,
                CostAmount TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS InventoryMovements (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                ProductId INTEGER NOT NULL REFERENCES Products(Id),
                MovementDate TEXT NOT NULL,
                Reference TEXT NOT NULL,
                Quantity TEXT NOT NULL,
                UnitCost TEXT NOT NULL,
                MovementType TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS PurchaseInvoices (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                CompanyId INTEGER NOT NULL REFERENCES Companies(Id),
                BranchId INTEGER NOT NULL REFERENCES Branches(Id),
                SupplierId INTEGER NOT NULL REFERENCES Suppliers(Id),
                Number TEXT NOT NULL,
                IssueDate TEXT NOT NULL,
                NetAmount TEXT NOT NULL,
                VatAmount TEXT NOT NULL,
                TotalAmount TEXT NOT NULL,
                Posted INTEGER NOT NULL DEFAULT 1,
                UNIQUE(CompanyId, Number)
            );
            CREATE TABLE IF NOT EXISTS PurchaseInvoiceLines (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                InvoiceId INTEGER NOT NULL REFERENCES PurchaseInvoices(Id) ON DELETE CASCADE,
                ProductId INTEGER NOT NULL REFERENCES Products(Id),
                Quantity TEXT NOT NULL,
                UnitCost TEXT NOT NULL,
                VatRate TEXT NOT NULL,
                NetAmount TEXT NOT NULL,
                VatAmount TEXT NOT NULL,
                TotalAmount TEXT NOT NULL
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
            INSERT OR IGNORE INTO Accounts(CompanyId, Code, Name, NameEn, NormalBalance) VALUES
                (1, '1100', 'العملاء', 'Accounts Receivable', 'Debit'),
                (1, '1200', 'المخزون', 'Inventory', 'Debit'),
                (1, '1300', 'المدينون المتنوعون', 'Other Receivables', 'Debit'),
                (1, '2000', 'الموردون', 'Accounts Payable', 'Credit'),
                (1, '2100', 'ضريبة القيمة المضافة المستحقة', 'VAT Payable', 'Credit'),
                (1, '2200', 'ضريبة القيمة المضافة المدخلة', 'VAT Input', 'Debit'),
                (1, '3000', 'إيرادات المبيعات', 'Sales Revenue', 'Credit'),
                (1, '3100', 'الأرصدة الافتتاحية', 'Opening Balances', 'Credit'),
                (1, '4000', 'تكلفة البضاعة المباعة', 'Cost of Goods Sold', 'Debit'),
                (1, '5000', 'المشتريات', 'Purchases', 'Debit'),
                (1, '5100', 'مصاريف المشتريات', 'Purchase Expenses', 'Debit');
            """;
        await command.ExecuteNonQueryAsync();
        await EnsureInitialUsersAsync(connection);
    }

    private static async Task EnsureInitialUsersAsync(SqliteConnection connection)
    {
        var users = new[]
        {
            ("admin", "مدير النظام", "Admin"),
            ("admin2", "مدير النظام الثاني", "Admin"),
            ("sales1", "مندوب المبيعات 1", "SalesRepresentative"),
            ("sales2", "مندوب المبيعات 2", "SalesRepresentative"),
            ("sales3", "مندوب المبيعات 3", "SalesRepresentative"),
            ("sales4", "مندوب المبيعات 4", "SalesRepresentative"),
            ("sales5", "مندوب المبيعات 5", "SalesRepresentative")
        };

        foreach (var (username, displayName, role) in users)
        {
            await using var command = connection.CreateCommand();
            command.CommandText = """
                INSERT OR IGNORE INTO Users(CompanyId, Username, PasswordHash, DisplayName, Role, IsActive)
                VALUES(1, $username, $passwordHash, $displayName, $role, 1);
                """;
            command.Parameters.AddWithValue("$username", username);
            command.Parameters.AddWithValue("$passwordHash", HashPassword(role == "Admin" ? "Admin@123" : "Sales@123"));
            command.Parameters.AddWithValue("$displayName", displayName);
            command.Parameters.AddWithValue("$role", role);
            await command.ExecuteNonQueryAsync();
        }
    }

    public static string HashPassword(string password)
    {
        using var rng = System.Security.Cryptography.RandomNumberGenerator.Create();
        var salt = new byte[16];
        rng.GetBytes(salt);
        var hash = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
            password, salt, 100_000, System.Security.Cryptography.HashAlgorithmName.SHA256, 32);
        return $"PBKDF2-SHA256$100000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public async Task<bool> VerifyPasswordAsync(string username, string password)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT PasswordHash FROM Users
            WHERE Username=$username AND IsActive=1;
            """;
        command.Parameters.AddWithValue("$username", username.Trim());
        var stored = await command.ExecuteScalarAsync() as string;
        if (stored is null)
            return false;

        var parts = stored.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2-SHA256")
            return false;
        if (!int.TryParse(parts[1], out var iterations))
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[2]);
            var expected = Convert.FromBase64String(parts[3]);
            var actual = System.Security.Cryptography.Rfc2898DeriveBytes.Pbkdf2(
                password, salt, iterations, System.Security.Cryptography.HashAlgorithmName.SHA256, expected.Length);
            return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    public async Task<(bool Valid, string Role, string DisplayName)> AuthenticateAsync(string username, string password)
    {
        if (!await VerifyPasswordAsync(username, password))
            return (false, "", "");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Role, DisplayName
            FROM Users
            WHERE Username=$username AND IsActive=1;
            """;
        command.Parameters.AddWithValue("$username", username.Trim());
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return (false, "", "");
        return (true, reader.GetString(0), reader.GetString(1));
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

    public async Task<decimal> GetSalesTotalAsync(long companyId)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT TotalAmount FROM SalesInvoices WHERE CompanyId=$companyId AND Posted=1;";
        command.Parameters.AddWithValue("$companyId", companyId);
        await using var reader = await command.ExecuteReaderAsync();
        decimal total = 0m;
        while (await reader.ReadAsync())
            total += decimal.Parse(reader.GetString(0), System.Globalization.CultureInfo.InvariantCulture);
        return total;
    }

    public async Task<decimal> GetInventoryValueAsync(long companyId)
    {
        var products = await GetProductsAsync(companyId);
        return products.Sum(product => decimal.Round(product.Stock * product.Cost, 2));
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

    public async Task<IReadOnlyList<SupplierRecord>> GetSuppliersAsync(long companyId)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Id, Name, Phone
            FROM Suppliers
            WHERE CompanyId=$companyId
            ORDER BY Name COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        await using var reader = await command.ExecuteReaderAsync();
        var suppliers = new List<SupplierRecord>();
        while (await reader.ReadAsync())
            suppliers.Add(new SupplierRecord(reader.GetInt64(0), reader.GetString(1), reader.GetString(2)));
        return suppliers;
    }

    public async Task AddSupplierAsync(long companyId, string name, string phone)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Supplier name is required.", nameof(name));

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        command.CommandText = """
            INSERT INTO Suppliers(CompanyId, Name, Phone)
            VALUES($companyId, $name, $phone);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$phone", phone.Trim());
        await command.ExecuteNonQueryAsync();
        await transaction.CommitAsync();
    }

    public async Task<IReadOnlyList<ProductRecord>> GetProductsAsync(long companyId)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT p.Id, p.Sku, p.Name, p.UnitPrice, p.Cost
            FROM Products p
            WHERE p.CompanyId = $companyId
            ORDER BY p.Name COLLATE NOCASE;
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        await using var reader = await command.ExecuteReaderAsync();
        var productRows = new List<(long Id, string Sku, string Name, decimal UnitPrice, decimal Cost)>();
        while (await reader.ReadAsync())
        {
            productRows.Add((
                reader.GetInt64(0), reader.GetString(1), reader.GetString(2),
                decimal.Parse(reader.GetString(3), System.Globalization.CultureInfo.InvariantCulture),
                decimal.Parse(reader.GetString(4), System.Globalization.CultureInfo.InvariantCulture)));
        }
        await reader.DisposeAsync();

        var products = new List<ProductRecord>(productRows.Count);
        foreach (var product in productRows)
        {
            command.Parameters.Clear();
            command.CommandText = "SELECT Quantity FROM InventoryMovements WHERE ProductId=$productId;";
            command.Parameters.AddWithValue("$productId", product.Id);
            await using var stockReader = await command.ExecuteReaderAsync();
            decimal stock = 0m;
            while (await stockReader.ReadAsync())
                stock += decimal.Parse(stockReader.GetString(0), System.Globalization.CultureInfo.InvariantCulture);
            products.Add(new ProductRecord(product.Id, product.Sku, product.Name,
                product.UnitPrice, product.Cost, stock));
        }
        return products;
    }

    public async Task AddProductAsync(long companyId, long branchId, string sku, string name,
        decimal unitPrice, decimal cost, decimal openingQuantity)
    {
        if (string.IsNullOrWhiteSpace(sku) || string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Product code and name are required.");
        if (unitPrice < 0 || cost < 0 || openingQuantity < 0)
            throw new ArgumentOutOfRangeException(nameof(openingQuantity),
                "Price, cost and opening quantity cannot be negative.");

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        command.CommandText = """
            INSERT INTO Products(CompanyId, Sku, Name, NameEn, UnitPrice, Cost, ReorderLevel)
            VALUES($companyId, $sku, $name, $name, $unitPrice, $cost, 0);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$sku", sku.Trim());
        command.Parameters.AddWithValue("$name", name.Trim());
        command.Parameters.AddWithValue("$unitPrice", ToDatabaseDecimal(unitPrice));
        command.Parameters.AddWithValue("$cost", ToDatabaseDecimal(cost));
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT last_insert_rowid();";
        var productId = Convert.ToInt64(await command.ExecuteScalarAsync());

        if (openingQuantity > 0)
        {
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO InventoryMovements(CompanyId, BranchId, ProductId, MovementDate,
                    Reference, Quantity, UnitCost, MovementType)
                VALUES($companyId, $branchId, $productId, $date, 'OPENING', $quantity, $cost, 'Opening');
                """;
            command.Parameters.AddWithValue("$companyId", companyId);
            command.Parameters.AddWithValue("$branchId", branchId);
            command.Parameters.AddWithValue("$productId", productId);
            command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$quantity", ToDatabaseDecimal(openingQuantity));
            command.Parameters.AddWithValue("$cost", ToDatabaseDecimal(cost));
            await command.ExecuteNonQueryAsync();

            var openingValue = decimal.Round(openingQuantity * cost, 2);
            if (openingValue > 0m)
            {
                var now = DateTime.UtcNow.ToString("O");
                command.Parameters.Clear();
                command.CommandText = """
                    INSERT INTO JournalEntries(CompanyId, BranchId, EntryDate, Reference, Description, Posted, CreatedAt)
                    VALUES($companyId, $branchId, $date, $reference, 'Opening inventory balance', 1, $date);
                    """;
                command.Parameters.AddWithValue("$companyId", companyId);
                command.Parameters.AddWithValue("$branchId", branchId);
                command.Parameters.AddWithValue("$date", now);
                command.Parameters.AddWithValue("$reference", $"OPEN-{sku.Trim()}");
                await command.ExecuteNonQueryAsync();
                command.CommandText = "SELECT last_insert_rowid();";
                var journalId = Convert.ToInt64(await command.ExecuteScalarAsync());
                await InsertJournalLineAsync(connection, (SqliteTransaction)transaction, journalId,
                    companyId, "1200", openingValue, 0m, "Opening inventory");
                await InsertJournalLineAsync(connection, (SqliteTransaction)transaction, journalId,
                    companyId, "3100", 0m, openingValue, "Opening balance equity");
            }
        }
        await transaction.CommitAsync();
    }

    public async Task<SalesInvoiceResult> PostSalesInvoiceAsync(long companyId, long branchId,
        long customerId, IReadOnlyList<SalesInvoiceLineRequest> lines)
    {
        if (lines.Count == 0)
            throw new ArgumentException("A sales invoice must contain at least one product.", nameof(lines));
        if (lines.Any(line => line.Quantity <= 0 || line.UnitPrice < 0 || line.VatRate < 0))
            throw new ArgumentException("Invoice quantities must be positive; prices and VAT rates cannot be negative.", nameof(lines));

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;
        command.CommandText = "SELECT COUNT(*) FROM Customers WHERE Id=$id AND CompanyId=$companyId;";
        command.Parameters.AddWithValue("$id", customerId);
        command.Parameters.AddWithValue("$companyId", companyId);
        if (Convert.ToInt64(await command.ExecuteScalarAsync()) != 1)
            throw new InvalidOperationException("The selected customer does not exist in this company.");

        decimal netTotal = 0m;
        decimal vatTotal = 0m;
        decimal costTotal = 0m;
        var reservedStock = new Dictionary<long, decimal>();
        var calculatedLines = new List<(SalesInvoiceLineRequest Line, decimal Net, decimal Vat, decimal Cost)>();
        foreach (var line in lines)
        {
            command.Parameters.Clear();
            command.CommandText = "SELECT Cost FROM Products WHERE Id=$productId AND CompanyId=$companyId;";
            command.Parameters.AddWithValue("$productId", line.ProductId);
            command.Parameters.AddWithValue("$companyId", companyId);
            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync())
                throw new InvalidOperationException($"Product {line.ProductId} does not exist in this company.");
            var cost = decimal.Parse(reader.GetString(0), System.Globalization.CultureInfo.InvariantCulture);
            await reader.DisposeAsync();
            command.Parameters.Clear();
            command.CommandText = "SELECT Quantity FROM InventoryMovements WHERE ProductId=$productId;";
            command.Parameters.AddWithValue("$productId", line.ProductId);
            await using var stockReader = await command.ExecuteReaderAsync();
            decimal available = 0m;
            while (await stockReader.ReadAsync())
                available += decimal.Parse(stockReader.GetString(0), System.Globalization.CultureInfo.InvariantCulture);
            await stockReader.DisposeAsync();
            reservedStock.TryGetValue(line.ProductId, out var previouslyReserved);
            if (line.Quantity + previouslyReserved > available)
                throw new InvalidOperationException($"Insufficient stock for product {line.ProductId}. Available: {available}.");
            reservedStock[line.ProductId] = previouslyReserved + line.Quantity;

            var net = decimal.Round(line.Quantity * line.UnitPrice, 2);
            var vat = decimal.Round(net * line.VatRate, 2);
            var costAmount = decimal.Round(line.Quantity * cost, 2);
            netTotal += net;
            vatTotal += vat;
            costTotal += costAmount;
            calculatedLines.Add((line, net, vat, costAmount));
        }

        var total = decimal.Round(netTotal + vatTotal, 2);
        var number = $"INV-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO SalesInvoices(CompanyId, BranchId, CustomerId, Number, IssueDate,
                NetAmount, VatAmount, TotalAmount, Posted)
            VALUES($companyId, $branchId, $customerId, $number, $date, $net, $vat, $total, 1);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$branchId", branchId);
        command.Parameters.AddWithValue("$customerId", customerId);
        command.Parameters.AddWithValue("$number", number);
        command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$net", ToDatabaseDecimal(netTotal));
        command.Parameters.AddWithValue("$vat", ToDatabaseDecimal(vatTotal));
        command.Parameters.AddWithValue("$total", ToDatabaseDecimal(total));
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT last_insert_rowid();";
        var invoiceId = Convert.ToInt64(await command.ExecuteScalarAsync());

        foreach (var row in calculatedLines)
        {
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO SalesInvoiceLines(InvoiceId, ProductId, Quantity, UnitPrice, VatRate,
                    NetAmount, VatAmount, TotalAmount, CostAmount)
                VALUES($invoiceId, $productId, $quantity, $unitPrice, $vatRate, $net, $vat, $total, $cost);
                """;
            command.Parameters.AddWithValue("$invoiceId", invoiceId);
            command.Parameters.AddWithValue("$productId", row.Line.ProductId);
            command.Parameters.AddWithValue("$quantity", ToDatabaseDecimal(row.Line.Quantity));
            command.Parameters.AddWithValue("$unitPrice", ToDatabaseDecimal(row.Line.UnitPrice));
            command.Parameters.AddWithValue("$vatRate", ToDatabaseDecimal(row.Line.VatRate));
            command.Parameters.AddWithValue("$net", ToDatabaseDecimal(row.Net));
            command.Parameters.AddWithValue("$vat", ToDatabaseDecimal(row.Vat));
            command.Parameters.AddWithValue("$total", ToDatabaseDecimal(row.Net + row.Vat));
            command.Parameters.AddWithValue("$cost", ToDatabaseDecimal(row.Cost));
            await command.ExecuteNonQueryAsync();

            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO InventoryMovements(CompanyId, BranchId, ProductId, MovementDate,
                    Reference, Quantity, UnitCost, MovementType)
                VALUES($companyId, $branchId, $productId, $date, $reference, $quantity, $cost, 'Sale');
                """;
            command.Parameters.AddWithValue("$companyId", companyId);
            command.Parameters.AddWithValue("$branchId", branchId);
            command.Parameters.AddWithValue("$productId", row.Line.ProductId);
            command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$reference", number);
            command.Parameters.AddWithValue("$quantity", ToDatabaseDecimal(-row.Line.Quantity));
            command.Parameters.AddWithValue("$cost", ToDatabaseDecimal(row.Cost));
            await command.ExecuteNonQueryAsync();
        }

        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO JournalEntries(CompanyId, BranchId, EntryDate, Reference, Description, Posted, CreatedAt)
            VALUES($companyId, $branchId, $date, $reference, 'Sales invoice posting', 1, $date);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$branchId", branchId);
        command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$reference", number);
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT last_insert_rowid();";
        var journalId = Convert.ToInt64(await command.ExecuteScalarAsync());

        var journalLines = new List<(string AccountCode, decimal Debit, decimal Credit)>
        {
            ("1100", total, 0m),
            ("3000", 0m, netTotal),
            ("2100", 0m, vatTotal),
            ("4000", costTotal, 0m),
            ("1200", 0m, costTotal)
        };
        if (journalLines.Sum(x => x.Debit) != journalLines.Sum(x => x.Credit))
            throw new InvalidOperationException("Generated sales journal is not balanced.");
        foreach (var line in journalLines.Where(x => x.Debit != 0m || x.Credit != 0m))
        {
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO JournalLines(JournalEntryId, AccountId, Debit, Credit, Description)
                SELECT $journalId, Id, $debit, $credit, $description
                FROM Accounts WHERE CompanyId=$companyId AND Code=$accountCode;
                """;
            command.Parameters.AddWithValue("$journalId", journalId);
            command.Parameters.AddWithValue("$debit", ToDatabaseDecimal(line.Debit));
            command.Parameters.AddWithValue("$credit", ToDatabaseDecimal(line.Credit));
            command.Parameters.AddWithValue("$description", line.AccountCode);
            command.Parameters.AddWithValue("$companyId", companyId);
            command.Parameters.AddWithValue("$accountCode", line.AccountCode);
            if (await command.ExecuteNonQueryAsync() != 1)
                throw new InvalidOperationException($"Required accounting account {line.AccountCode} is missing.");
        }

        await transaction.CommitAsync();
        return new SalesInvoiceResult(invoiceId, number, netTotal, vatTotal, total);
    }

    public async Task<PurchaseInvoiceResult> PostPurchaseInvoiceAsync(long companyId, long branchId,
        long supplierId, IReadOnlyList<PurchaseInvoiceLineRequest> lines)
    {
        if (lines.Count == 0)
            throw new ArgumentException("A purchase invoice must contain at least one product.", nameof(lines));
        if (lines.Any(line => line.Quantity <= 0 || line.UnitCost < 0 || line.VatRate < 0))
            throw new ArgumentException("Purchase quantities must be positive; costs and VAT rates cannot be negative.", nameof(lines));

        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using var command = connection.CreateCommand();
        command.Transaction = (SqliteTransaction)transaction;

        command.CommandText = "SELECT COUNT(*) FROM Suppliers WHERE Id=$id AND CompanyId=$companyId;";
        command.Parameters.AddWithValue("$id", supplierId);
        command.Parameters.AddWithValue("$companyId", companyId);
        if (Convert.ToInt64(await command.ExecuteScalarAsync()) != 1)
            throw new InvalidOperationException("The selected supplier does not exist in this company.");

        decimal netTotal = 0m;
        decimal vatTotal = 0m;
        var calculatedLines = new List<(PurchaseInvoiceLineRequest Line, decimal Net, decimal Vat)>();
        foreach (var line in lines)
        {
            command.Parameters.Clear();
            command.CommandText = "SELECT COUNT(*) FROM Products WHERE Id=$productId AND CompanyId=$companyId;";
            command.Parameters.AddWithValue("$productId", line.ProductId);
            command.Parameters.AddWithValue("$companyId", companyId);
            if (Convert.ToInt64(await command.ExecuteScalarAsync()) != 1)
                throw new InvalidOperationException($"Product {line.ProductId} does not exist in this company.");

            var net = decimal.Round(line.Quantity * line.UnitCost, 2);
            var vat = decimal.Round(net * line.VatRate, 2);
            netTotal += net;
            vatTotal += vat;
            calculatedLines.Add((line, net, vat));
        }

        var total = decimal.Round(netTotal + vatTotal, 2);
        var number = $"PINV-{DateTime.UtcNow:yyyyMMddHHmmssfff}";
        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO PurchaseInvoices(CompanyId, BranchId, SupplierId, Number, IssueDate,
                NetAmount, VatAmount, TotalAmount, Posted)
            VALUES($companyId, $branchId, $supplierId, $number, $date, $net, $vat, $total, 1);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$branchId", branchId);
        command.Parameters.AddWithValue("$supplierId", supplierId);
        command.Parameters.AddWithValue("$number", number);
        command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$net", ToDatabaseDecimal(netTotal));
        command.Parameters.AddWithValue("$vat", ToDatabaseDecimal(vatTotal));
        command.Parameters.AddWithValue("$total", ToDatabaseDecimal(total));
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT last_insert_rowid();";
        var invoiceId = Convert.ToInt64(await command.ExecuteScalarAsync());

        foreach (var row in calculatedLines)
        {
            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO PurchaseInvoiceLines(InvoiceId, ProductId, Quantity, UnitCost, VatRate,
                    NetAmount, VatAmount, TotalAmount)
                VALUES($invoiceId, $productId, $quantity, $unitCost, $vatRate, $net, $vat, $total);
                """;
            command.Parameters.AddWithValue("$invoiceId", invoiceId);
            command.Parameters.AddWithValue("$productId", row.Line.ProductId);
            command.Parameters.AddWithValue("$quantity", ToDatabaseDecimal(row.Line.Quantity));
            command.Parameters.AddWithValue("$unitCost", ToDatabaseDecimal(row.Line.UnitCost));
            command.Parameters.AddWithValue("$vatRate", ToDatabaseDecimal(row.Line.VatRate));
            command.Parameters.AddWithValue("$net", ToDatabaseDecimal(row.Net));
            command.Parameters.AddWithValue("$vat", ToDatabaseDecimal(row.Vat));
            command.Parameters.AddWithValue("$total", ToDatabaseDecimal(row.Net + row.Vat));
            await command.ExecuteNonQueryAsync();

            command.Parameters.Clear();
            command.CommandText = """
                INSERT INTO InventoryMovements(CompanyId, BranchId, ProductId, MovementDate,
                    Reference, Quantity, UnitCost, MovementType)
                VALUES($companyId, $branchId, $productId, $date, $reference, $quantity, $unitCost, 'Purchase');
                """;
            command.Parameters.AddWithValue("$companyId", companyId);
            command.Parameters.AddWithValue("$branchId", branchId);
            command.Parameters.AddWithValue("$productId", row.Line.ProductId);
            command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
            command.Parameters.AddWithValue("$reference", number);
            command.Parameters.AddWithValue("$quantity", ToDatabaseDecimal(row.Line.Quantity));
            command.Parameters.AddWithValue("$unitCost", ToDatabaseDecimal(row.Line.UnitCost));
            await command.ExecuteNonQueryAsync();
        }

        command.Parameters.Clear();
        command.CommandText = """
            INSERT INTO JournalEntries(CompanyId, BranchId, EntryDate, Reference, Description, Posted, CreatedAt)
            VALUES($companyId, $branchId, $date, $reference, 'Purchase invoice posting', 1, $date);
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$branchId", branchId);
        command.Parameters.AddWithValue("$date", DateTime.UtcNow.ToString("O"));
        command.Parameters.AddWithValue("$reference", number);
        await command.ExecuteNonQueryAsync();
        command.CommandText = "SELECT last_insert_rowid();";
        var journalId = Convert.ToInt64(await command.ExecuteScalarAsync());

        await InsertJournalLineAsync(connection, (SqliteTransaction)transaction, journalId, companyId,
            "1200", netTotal, 0m, "Inventory purchase");
        if (vatTotal > 0m)
            await InsertJournalLineAsync(connection, (SqliteTransaction)transaction, journalId, companyId,
                "2200", vatTotal, 0m, "VAT input");
        await InsertJournalLineAsync(connection, (SqliteTransaction)transaction, journalId, companyId,
            "2000", 0m, total, "Accounts payable");

        await transaction.CommitAsync();
        return new PurchaseInvoiceResult(invoiceId, number, netTotal, vatTotal, total);
    }

    public async Task<IReadOnlyList<TrialBalanceRecord>> GetTrialBalanceAsync(long companyId)
    {
        await using var connection = new SqliteConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT a.Code, a.Name, a.NameEn,
                   COALESCE(SUM(CAST(jl.Debit AS REAL)), 0),
                   COALESCE(SUM(CAST(jl.Credit AS REAL)), 0)
            FROM Accounts a
            LEFT JOIN JournalLines jl ON jl.AccountId=a.Id
            LEFT JOIN JournalEntries je ON je.Id=jl.JournalEntryId AND je.Posted=1
            WHERE a.CompanyId=$companyId AND (je.CompanyId=$companyId OR je.Id IS NULL)
            GROUP BY a.Id, a.Code, a.Name, a.NameEn
            HAVING ABS(SUM(CAST(jl.Debit AS REAL)) - SUM(CAST(jl.Credit AS REAL))) > 0.001
               OR SUM(CAST(jl.Debit AS REAL)) + SUM(CAST(jl.Credit AS REAL)) > 0.001
            ORDER BY a.Code;
            """;
        command.Parameters.AddWithValue("$companyId", companyId);
        await using var reader = await command.ExecuteReaderAsync();
        var records = new List<TrialBalanceRecord>();
        while (await reader.ReadAsync())
        {
            records.Add(new TrialBalanceRecord(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                decimal.Round(Convert.ToDecimal(reader.GetDouble(3)), 2),
                decimal.Round(Convert.ToDecimal(reader.GetDouble(4)), 2)));
        }
        return records;
    }

    public async Task CreateBackupAsync(string backupPath)
    {
        var fullBackupPath = Path.GetFullPath(backupPath);
        if (string.Equals(fullBackupPath, _databasePath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Backup path must be different from the active database.", nameof(backupPath));
        Directory.CreateDirectory(Path.GetDirectoryName(fullBackupPath)!);

        var destination = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = fullBackupPath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            Pooling = false
        }.ToString());
        await using var source = new SqliteConnection(_connectionString);
        await using (destination)
        {
            await source.OpenAsync();
            await destination.OpenAsync();
            source.BackupDatabase(destination);
        }
    }

    public async Task RestoreBackupAsync(string backupPath)
    {
        var fullBackupPath = Path.GetFullPath(backupPath);
        if (!File.Exists(fullBackupPath))
            throw new FileNotFoundException("Backup file was not found.", fullBackupPath);
        if (string.Equals(fullBackupPath, _databasePath, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("The selected backup is already the active database.", nameof(backupPath));

        var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = fullBackupPath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false
        }.ToString());
        await using (source)
        await using (var destination = new SqliteConnection(_connectionString))
        {
            await source.OpenAsync();
            await using var check = source.CreateCommand();
            check.CommandText = "PRAGMA integrity_check;";
            var integrity = Convert.ToString(await check.ExecuteScalarAsync());
            if (!string.Equals(integrity, "ok", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"Backup integrity check failed: {integrity}");

            check.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='Companies';";
            if (Convert.ToInt64(await check.ExecuteScalarAsync()) != 1)
                throw new InvalidDataException("The selected file is not an ERP MASTER database backup.");

            await destination.OpenAsync();
            source.BackupDatabase(destination);
        }
        await InitializeAsync();
    }

    private static string ToDatabaseDecimal(decimal value) =>
        value.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static async Task InsertJournalLineAsync(SqliteConnection connection, SqliteTransaction transaction,
        long journalId, long companyId, string accountCode, decimal debit, decimal credit, string description)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO JournalLines(JournalEntryId, AccountId, Debit, Credit, Description)
            SELECT $journalId, Id, $debit, $credit, $description
            FROM Accounts WHERE CompanyId=$companyId AND Code=$accountCode;
            """;
        command.Parameters.AddWithValue("$journalId", journalId);
        command.Parameters.AddWithValue("$debit", ToDatabaseDecimal(debit));
        command.Parameters.AddWithValue("$credit", ToDatabaseDecimal(credit));
        command.Parameters.AddWithValue("$description", description);
        command.Parameters.AddWithValue("$companyId", companyId);
        command.Parameters.AddWithValue("$accountCode", accountCode);
        if (await command.ExecuteNonQueryAsync() != 1)
            throw new InvalidOperationException($"Required accounting account {accountCode} is missing.");
    }
}

public sealed record CustomerRecord(long Id, string Name, string Phone, decimal CreditLimit);
public sealed record SupplierRecord(long Id, string Name, string Phone);
public sealed record ProductRecord(long Id, string Sku, string Name, decimal UnitPrice, decimal Cost, decimal Stock);
public sealed record SalesInvoiceLineRequest(long ProductId, decimal Quantity, decimal UnitPrice, decimal VatRate);
public sealed record SalesInvoiceResult(long Id, string Number, decimal Net, decimal Vat, decimal Total);
public sealed record PurchaseInvoiceLineRequest(long ProductId, decimal Quantity, decimal UnitCost, decimal VatRate);
public sealed record PurchaseInvoiceResult(long Id, string Number, decimal Net, decimal Vat, decimal Total);
public sealed record TrialBalanceRecord(string Code, string Name, string NameEn, decimal Debit, decimal Credit);
