using System.Collections.Generic;
using ToyStoreApp.DataAccess;
using ToyStoreApp.Domain;

namespace ToyStoreApp.BusinessLogic
{
    /// <summary>
    /// Сервисный слой для работы с заказами.
    /// </summary>
    public static class OrderManager
    {
        public static List<Order> GetAll()
            => DbManager.GetOrders();

        public static Order? GetById(int id)
            => DbManager.GetOrderById(id);

        public static int Create(Order order)
            => DbManager.InsertOrder(order);

        public static void Update(Order order)
            => DbManager.UpdateOrder(order);

        public static void Delete(int orderId)
            => DbManager.DeleteOrder(orderId);
    }
}
