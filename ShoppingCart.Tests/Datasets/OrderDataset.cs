using ShoppingCart.Models;
using ShoppingCart.Utility;

namespace ShoppingCart.Tests.Datasets
{
    public static class OrderDataset
    {
        public static List<OrderHeader> GetOrderHeaders() => new List<OrderHeader>
        {
            new OrderHeader
            {
                Id = 1,
                ApplicationUserId = "user-1",
                ApplicationUser = new ApplicationUser
                {
                    Id = "user-1",
                    Name = "Ivan Petrenko",
                    Email = "ivan@example.com",
                    City = "Kharkiv"
                },
                DateOfOrder = new DateTime(2026, 12, 10, 10, 30, 0),
                OrderTotal = 1450.0,
                OrderStatus = OrderStatus.StatusApproved,
                PaymentStatus = PaymentStatus.StatusApproved,
                PaymentIntentId = "pi_test_98765",
                Name = "Ivan Petrenko",
                Phone = "+380501112233",
                Address = "Nauky Ave 14",
                City = "Kharkiv",
                State = "Kharkivska",
                PostalCode = "61166"
            },
            new OrderHeader
            {
                Id = 2,
                ApplicationUserId = "user-2",
                ApplicationUser = new ApplicationUser
                {
                    Id = "user-2",
                    Name = "Olena Koval",
                    Email = "olena@example.com",
                    City = "Kyiv"
                },
                DateOfOrder = new DateTime(2026, 12, 12, 14, 15, 0),
                OrderTotal = 620.0,
                OrderStatus = OrderStatus.StatusPending,
                PaymentStatus = PaymentStatus.StatusPending,
                Name = "Olena Koval",
                Phone = "+380672223344",
                Address = "Khreshchatyk 22",
                City = "Kyiv",
                State = "Kyivska",
                PostalCode = "01001"
            },
            new OrderHeader
            {
                Id = 3,
                ApplicationUserId = "user-3",
                ApplicationUser = new ApplicationUser
                {
                    Id = "user-3",
                    Name = "Dmytro Bondar",
                    Email = "dmytro@example.com",
                    City = "Lviv"
                },
                DateOfOrder = new DateTime(2026, 12, 15, 9, 0, 0),
                OrderTotal = 0.0,
                OrderStatus = OrderStatus.StatusPending,
                PaymentStatus = PaymentStatus.StatusPaymentDelayed,
                Name = "Dmytro Bondar",
                Phone = "+380933334455",
                Address = "Svobody Ave 5",
                City = "Lviv",
                State = "Lvivska",
                PostalCode = "79000"
            }
        };

        public static List<OrderDetail> GetOrderDetails() => new List<OrderDetail>
        {
            new OrderDetail
            {
                Id = 10,
                OrderHeaderId = 1,
                ProductId = 101,
                Product = new Product { Id = 101, Name = "Wireless Mouse", Description = "Optical mouse", Price = 450.0, CategoryId = 1 },
                Price = 450.0,
                Count = 1
            },
            new OrderDetail
            {
                Id = 11,
                OrderHeaderId = 1,
                ProductId = 102,
                Product = new Product { Id = 102, Name = "Mechanical Keyboard", Description = "USB keyboard", Price = 1000.0, CategoryId = 1 },
                Price = 1000.0,
                Count = 1
            },
            new OrderDetail
            {
                Id = 12,
                OrderHeaderId = 2,
                ProductId = 103,
                Product = new Product { Id = 103, Name = "USB-C Hub", Description = "4-port hub", Price = 310.0, CategoryId = 2 },
                Price = 310.0,
                Count = 2
            }
        };
    }
}
