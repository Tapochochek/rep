using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace ToyStoreApp.Domain
{
    /// <summary>Базовый класс с INotifyPropertyChanged</summary>
    public class NotifyBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Товар — таблица Tovar в Demo.db
    /// </summary>
    public class Product : NotifyBase
    {
        public int    ProductId        { get; set; }
        public string Article          { get; set; } = "";
        public string Name             { get; set; } = "";
        public string UnitName         { get; set; } = "";   // Unity — текст в Demo.db
        public double Price            { get; set; }
        public int    SupplierId       { get; set; }
        public int    ManufacturerId   { get; set; }
        public int    CategoryId       { get; set; }
        public int    Discount         { get; set; }
        public int    Stock            { get; set; }
        public string Description      { get; set; } = "";
        public string PhotoPath        { get; set; } = "";

        // Денормализованные поля для отображения
        public string CategoryName     { get; set; } = "";
        public string ManufacturerName { get; set; } = "";
        public string SupplierName     { get; set; } = "";

        /// <summary>Итоговая цена с учётом скидки</summary>
        public double FinalPrice => Price * (1.0 - Discount / 100.0);

        /// <summary>Есть ли скидка</summary>
        public bool HasDiscount => Discount > 0;
    }

    /// <summary>
    /// Пользователь — таблица User в Demo.db
    /// </summary>
    public class User
    {
        public int    UserId   { get; set; }
        public int    RoleId   { get; set; }
        public string FullName { get; set; } = "";
        public string Login    { get; set; } = "";
        public string Password { get; set; } = "";
        public string RoleName { get; set; } = "";
    }

    /// <summary>
    /// Заказ — таблица Order в Demo.db
    /// </summary>
    public class Order
    {
        public int    OrderId       { get; set; }
        public string OrderDate     { get; set; } = "";
        public string DeliveryDate  { get; set; } = "";
        public int    ClientId      { get; set; }
        public int    PickupId      { get; set; }
        public int    PickupCode    { get; set; }
        public string StatusName    { get; set; } = "";

        // Денормализованные поля
        public string PickupAddress { get; set; } = "";
        public string ClientName    { get; set; } = "";
    }

    // Справочники

    public class Category
    {
        public int    CategoryId { get; set; }
        public string Name       { get; set; } = "";
        public override string ToString() => Name;
    }

    public class Manufacturer
    {
        public int    ManufacturerId { get; set; }
        public string Name           { get; set; } = "";
        public override string ToString() => Name;
    }

    public class Supplier
    {
        public int    SupplierId { get; set; }
        public string Name       { get; set; } = "";
        public override string ToString() => Name;
    }

    public class PickupPoint
    {
        public int    PickupId { get; set; }
        public string Address  { get; set; } = "";
        public override string ToString() => Address;
    }

    public class OrderStatus
    {
        public int    StatusId { get; set; }
        public string Name     { get; set; } = "";
        public override string ToString() => Name;
    }

    public class Role
    {
        public int    RoleId { get; set; }
        public string Name   { get; set; } = "";
        public override string ToString() => Name;
    }

    // В Demo.db единица измерения хранится как TEXT (колонка Unity в Tovar).
    // UnitId здесь — просто порядковый номер для ComboBox, не FK в БД.
    public class Unit
    {
        public int    UnitId { get; set; }
        public string Name   { get; set; } = "";
        public override string ToString() => Name;
    }
}
