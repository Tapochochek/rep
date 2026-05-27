using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using ToyStoreApp.Domain;

namespace ToyStoreApp.DataAccess
{
    /// <summary>
    /// Работа с SQLite-базой Demo.db.
    ///
    /// Таблицы Demo.db:
    ///   Role         (Id, Role)
    ///   User         (Id, RoleId, FIO, Login, Password)
    ///   Supplier     (Id, NameSupplier)
    ///   Manufacturer (Id, Name)
    ///   TovarKategory(Id, Name)
    ///   Tovar        (Id, Article, NameTovar, Unity[TEXT], Cost, SupplierId,
    ///                  ManufacturerId, TovarKategory, Sale, CountOnStorage, Description, Photo)
    ///   PickPoint    (Id, Adress)
    ///   Order        (Id, OrderDate, DeliveryDate, UserId, IDPickPoint, ReceiptCode, Status[TEXT])
    ///   OrderProduct (OrderId, ProductArticle, Quantity)
    /// </summary>
    public static class DbManager
    {
        public static string DbPath { get; } =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Demo.db");

        public static string ConnectionString => $"Data Source={DbPath}";

        public static SqliteConnection GetConnection()
        {
            var conn = new SqliteConnection(ConnectionString);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "PRAGMA foreign_keys = ON";
            cmd.ExecuteNonQuery();
            return conn;
        }

        /// <summary>
        /// Заглушка — Demo.db уже содержит готовую схему и данные, ничего создавать не нужно.
        /// Метод оставлен для совместимости с AuthWindow.
        /// </summary>
        public static void EnsureSchema() { }

        // ─── Авторизация ───────────────────────────────────────────────────────

        public static User? AuthenticateUser(string login, string password)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT u.Id, u.RoleId, u.FIO, u.Login, r.Role
                FROM User u
                JOIN Role r ON u.RoleId = r.Id
                WHERE u.Login = $login AND u.Password = $password";
            cmd.Parameters.AddWithValue("$login",    login);
            cmd.Parameters.AddWithValue("$password", password);

            using var rdr = cmd.ExecuteReader();
            if (!rdr.Read()) return null;
            return new User
            {
                UserId   = rdr.GetInt32(0),
                RoleId   = rdr.GetInt32(1),
                FullName = rdr.GetString(2),
                Login    = rdr.GetString(3),
                RoleName = rdr.GetString(4),
            };
        }

        // ─── Товары (Tovar) ────────────────────────────────────────────────────

        public static List<Product> GetProducts(string? searchTerm    = null,
                                                string? supplierFilter = null,
                                                string  sortMode       = "none")
        {
            var sql = @"
                SELECT t.Id, t.Article, t.NameTovar, t.Unity, t.Cost,
                       t.SupplierId, t.ManufacturerId, t.TovarKategory,
                       t.Sale, t.CountOnStorage, t.Description, t.Photo,
                       k.Name, m.Name, s.NameSupplier
                FROM Tovar t
                JOIN TovarKategory k ON t.TovarKategory  = k.Id
                JOIN Manufacturer  m ON t.ManufacturerId = m.Id
                JOIN Supplier      s ON t.SupplierId     = s.Id
                WHERE 1=1";

            if (!string.IsNullOrWhiteSpace(searchTerm))
                sql += " AND (t.NameTovar LIKE $search OR t.Article LIKE $search)";
            if (!string.IsNullOrWhiteSpace(supplierFilter))
                sql += " AND s.NameSupplier = $supplier";

            sql += sortMode switch
            {
                "stockAsc"   => " ORDER BY t.CountOnStorage ASC",
                "stockDesc"  => " ORDER BY t.CountOnStorage DESC",
                "price_asc"  => " ORDER BY t.Cost ASC",
                "price_desc" => " ORDER BY t.Cost DESC",
                _            => " ORDER BY t.Id",
            };

            var list = new List<Product>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = sql;
            if (!string.IsNullOrWhiteSpace(searchTerm))
                cmd.Parameters.AddWithValue("$search", $"%{searchTerm}%");
            if (!string.IsNullOrWhiteSpace(supplierFilter))
                cmd.Parameters.AddWithValue("$supplier", supplierFilter);

            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(ReadProduct(rdr));
            return list;
        }

        public static Product? GetProductById(int id)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT t.Id, t.Article, t.NameTovar, t.Unity, t.Cost,
                       t.SupplierId, t.ManufacturerId, t.TovarKategory,
                       t.Sale, t.CountOnStorage, t.Description, t.Photo,
                       k.Name, m.Name, s.NameSupplier
                FROM Tovar t
                JOIN TovarKategory k ON t.TovarKategory  = k.Id
                JOIN Manufacturer  m ON t.ManufacturerId = m.Id
                JOIN Supplier      s ON t.SupplierId     = s.Id
                WHERE t.Id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            using var rdr = cmd.ExecuteReader();
            if (!rdr.Read()) return null;
            return ReadProduct(rdr);
        }

        private static Product ReadProduct(SqliteDataReader rdr) => new()
        {
            ProductId        = rdr.GetInt32(0),
            Article          = rdr.GetString(1),
            Name             = rdr.GetString(2),
            UnitName         = rdr.IsDBNull(3)  ? "" : rdr.GetString(3),
            Price            = rdr.GetDouble(4),
            SupplierId       = rdr.GetInt32(5),
            ManufacturerId   = rdr.GetInt32(6),
            CategoryId       = rdr.GetInt32(7),
            Discount         = rdr.IsDBNull(8)  ? 0  : rdr.GetInt32(8),
            Stock            = rdr.IsDBNull(9)  ? 0  : rdr.GetInt32(9),
            Description      = rdr.IsDBNull(10) ? "" : rdr.GetString(10),
            PhotoPath        = rdr.IsDBNull(11) ? "" : rdr.GetString(11),
            CategoryName     = rdr.GetString(12),
            ManufacturerName = rdr.GetString(13),
            SupplierName     = rdr.GetString(14),
        };

        public static int InsertProduct(Product p)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO Tovar
                    (Article, NameTovar, Unity, Cost, SupplierId, ManufacturerId,
                     TovarKategory, Sale, CountOnStorage, Description, Photo)
                VALUES
                    ($article, $name, $unit, $cost, $supplier, $manufacturer,
                     $category, $sale, $stock, $desc, $photo);
                SELECT last_insert_rowid();";
            BindProductParams(cmd, p);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public static void UpdateProduct(Product p)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE Tovar SET
                    Article        = $article,
                    NameTovar      = $name,
                    Unity          = $unit,
                    Cost           = $cost,
                    SupplierId     = $supplier,
                    ManufacturerId = $manufacturer,
                    TovarKategory  = $category,
                    Sale           = $sale,
                    CountOnStorage = $stock,
                    Description    = $desc,
                    Photo          = $photo
                WHERE Id = $id";
            BindProductParams(cmd, p);
            cmd.Parameters.AddWithValue("$id", p.ProductId);
            cmd.ExecuteNonQuery();
        }

        private static void BindProductParams(SqliteCommand cmd, Product p)
        {
            cmd.Parameters.AddWithValue("$article",      p.Article);
            cmd.Parameters.AddWithValue("$name",         p.Name);
            cmd.Parameters.AddWithValue("$unit",         p.UnitName);
            cmd.Parameters.AddWithValue("$cost",         p.Price);
            cmd.Parameters.AddWithValue("$supplier",     p.SupplierId);
            cmd.Parameters.AddWithValue("$manufacturer", p.ManufacturerId);
            cmd.Parameters.AddWithValue("$category",     p.CategoryId);
            cmd.Parameters.AddWithValue("$sale",         p.Discount);
            cmd.Parameters.AddWithValue("$stock",        p.Stock);
            cmd.Parameters.AddWithValue("$desc",         p.Description ?? "");
            cmd.Parameters.AddWithValue("$photo",        p.PhotoPath   ?? "");
        }

        public static bool IsProductInOrder(int productId)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT COUNT(*) FROM OrderProduct op
                JOIN Tovar t ON t.Article = op.ProductArticle
                WHERE t.Id = $id";
            cmd.Parameters.AddWithValue("$id", productId);
            return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
        }

        public static void DeleteProduct(int productId)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM Tovar WHERE Id = $id";
            cmd.Parameters.AddWithValue("$id", productId);
            cmd.ExecuteNonQuery();
        }

        // ─── Справочники ───────────────────────────────────────────────────────

        public static List<Category> GetCategories()
        {
            var list = new List<Category>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Name FROM TovarKategory ORDER BY Name";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new Category { CategoryId = rdr.GetInt32(0), Name = rdr.GetString(1) });
            return list;
        }

        public static List<Manufacturer> GetManufacturers()
        {
            var list = new List<Manufacturer>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Name FROM Manufacturer ORDER BY Name";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new Manufacturer { ManufacturerId = rdr.GetInt32(0), Name = rdr.GetString(1) });
            return list;
        }

        public static List<Supplier> GetSuppliers()
        {
            var list = new List<Supplier>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, NameSupplier FROM Supplier ORDER BY NameSupplier";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new Supplier { SupplierId = rdr.GetInt32(0), Name = rdr.GetString(1) });
            return list;
        }

        /// <summary>
        /// В Demo.db единица измерения — текстовая колонка Unity в Tovar.
        /// Возвращаем уникальные значения как псевдо-объекты Unit.
        /// </summary>
        public static List<Unit> GetUnits()
        {
            var list = new List<Unit>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT DISTINCT Unity FROM Tovar WHERE Unity IS NOT NULL ORDER BY Unity";
            int idx = 1;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new Unit { UnitId = idx++, Name = rdr.GetString(0) });
            return list;
        }

        public static List<PickupPoint> GetPickupPoints()
        {
            var list = new List<PickupPoint>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = "SELECT Id, Adress FROM PickPoint ORDER BY Id";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new PickupPoint { PickupId = rdr.GetInt32(0), Address = rdr.GetString(1) });
            return list;
        }

        /// <summary>
        /// В Demo.db статус хранится как TEXT в колонке Status таблицы Order.
        /// Возвращаем уникальные строки-статусы как псевдо-объекты OrderStatus.
        /// </summary>
        public static List<OrderStatus> GetOrderStatuses()
        {
            var list = new List<OrderStatus>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"SELECT DISTINCT Status FROM ""Order""
                                WHERE Status IS NOT NULL ORDER BY Status";
            int idx = 1;
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new OrderStatus { StatusId = idx++, Name = rdr.GetString(0) });
            return list;
        }

        public static List<User> GetClientUsers()
        {
            var list = new List<User>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            // В Demo.db роль клиента называется "Авторизованный пользователь"
            cmd.CommandText = @"
                SELECT u.Id, u.RoleId, u.FIO, u.Login, r.Role
                FROM User u
                JOIN Role r ON u.RoleId = r.Id
                WHERE r.Role = 'Авторизованный пользователь'
                ORDER BY u.FIO";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(new User
                {
                    UserId   = rdr.GetInt32(0),
                    RoleId   = rdr.GetInt32(1),
                    FullName = rdr.GetString(2),
                    Login    = rdr.GetString(3),
                    RoleName = rdr.GetString(4),
                });
            return list;
        }

        // ─── Заказы (Order) ────────────────────────────────────────────────────

        public static List<Order> GetOrders()
        {
            var list = new List<Order>();
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT o.Id, o.OrderDate, o.DeliveryDate,
                       o.UserId, o.IDPickPoint, o.ReceiptCode, o.Status,
                       pp.Adress, u.FIO
                FROM ""Order"" o
                JOIN PickPoint pp ON o.IDPickPoint = pp.Id
                JOIN User      u  ON o.UserId      = u.Id
                ORDER BY o.Id";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
                list.Add(ReadOrder(rdr));
            return list;
        }

        public static Order? GetOrderById(int id)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                SELECT o.Id, o.OrderDate, o.DeliveryDate,
                       o.UserId, o.IDPickPoint, o.ReceiptCode, o.Status,
                       pp.Adress, u.FIO
                FROM ""Order"" o
                JOIN PickPoint pp ON o.IDPickPoint = pp.Id
                JOIN User      u  ON o.UserId      = u.Id
                WHERE o.Id = $id";
            cmd.Parameters.AddWithValue("$id", id);
            using var rdr = cmd.ExecuteReader();
            if (!rdr.Read()) return null;
            return ReadOrder(rdr);
        }

        private static Order ReadOrder(SqliteDataReader rdr) => new()
        {
            OrderId       = rdr.GetInt32(0),
            OrderDate     = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
            DeliveryDate  = rdr.IsDBNull(2) ? "" : rdr.GetString(2),
            ClientId      = rdr.GetInt32(3),
            PickupId      = rdr.GetInt32(4),
            PickupCode    = rdr.IsDBNull(5) ? 0  : rdr.GetInt32(5),
            StatusName    = rdr.IsDBNull(6) ? "" : rdr.GetString(6),
            PickupAddress = rdr.GetString(7),
            ClientName    = rdr.GetString(8),
        };

        public static int InsertOrder(Order o)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                INSERT INTO ""Order""
                    (OrderDate, DeliveryDate, UserId, IDPickPoint, ReceiptCode, Status)
                VALUES
                    ($orderDate, $deliveryDate, $client, $pickup, $code, $status);
                SELECT last_insert_rowid();";
            BindOrderParams(cmd, o);
            return Convert.ToInt32(cmd.ExecuteScalar());
        }

        public static void UpdateOrder(Order o)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"
                UPDATE ""Order"" SET
                    OrderDate    = $orderDate,
                    DeliveryDate = $deliveryDate,
                    UserId       = $client,
                    IDPickPoint  = $pickup,
                    ReceiptCode  = $code,
                    Status       = $status
                WHERE Id = $id";
            BindOrderParams(cmd, o);
            cmd.Parameters.AddWithValue("$id", o.OrderId);
            cmd.ExecuteNonQuery();
        }

        public static void DeleteOrder(int orderId)
        {
            using var conn = GetConnection();
            using var cmd  = conn.CreateCommand();
            cmd.CommandText = @"DELETE FROM ""Order"" WHERE Id = $id";
            cmd.Parameters.AddWithValue("$id", orderId);
            cmd.ExecuteNonQuery();
        }

        private static void BindOrderParams(SqliteCommand cmd, Order o)
        {
            cmd.Parameters.AddWithValue("$orderDate",    o.OrderDate    ?? "");
            cmd.Parameters.AddWithValue("$deliveryDate", o.DeliveryDate ?? "");
            cmd.Parameters.AddWithValue("$client",       o.ClientId);
            cmd.Parameters.AddWithValue("$pickup",       o.PickupId);
            cmd.Parameters.AddWithValue("$code",         o.PickupCode);
            cmd.Parameters.AddWithValue("$status",       o.StatusName   ?? "");
        }
    }
}
