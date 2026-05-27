using System.Collections.Generic;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.BusinessLogic
{
    /// <summary>
    /// Сервисный слой для работы с товарами.
    /// Содержит бизнес-логику, не зависящую от UI.
    /// </summary>
    public static class ProductManager
    {
        /// <summary>Получить список товаров с фильтрацией и сортировкой.</summary>
        public static List<Product> GetFiltered(string? search, string? supplier, string sortMode)
            => DbManager.GetProducts(search, supplier, sortMode);

        /// <summary>Проверить, можно ли удалить товар (не входит ни в один заказ).</summary>
        public static bool CanDelete(int productId)
            => !DbManager.IsProductInOrder(productId);

        /// <summary>Удалить товар по Id.</summary>
        public static void Delete(int productId)
            => DbManager.DeleteProduct(productId);
    }
}
