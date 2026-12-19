using Moq;
using ShoppingCart.DataAccess.Repositories;
using ShoppingCart.DataAccess.ViewModels;
using ShoppingCart.Models;
using ShoppingCart.Tests.Datasets;
using ShoppingCart.Utility;
using ShoppingCart.Web.Areas.Admin.Controllers;
using Stripe;
using System.Linq.Expressions;
using System.Net.Http;
using Xunit;

namespace ShoppingCart.Tests
{
    public class OrderControllerTests : IDisposable
    {
        private readonly Mock<IOrderHeaderRepository> _orderHeaderRepoMock;
        private readonly Mock<IOrderDetailRepository> _orderDetailRepoMock;
        private readonly Mock<IUnitOfWork> _unitOfWorkMock;
        private readonly OrderController _controller;
        private readonly IStripeClient _originalStripeClient;

        public OrderControllerTests()
        {
            _originalStripeClient = StripeConfiguration.StripeClient;
            _orderHeaderRepoMock = new Mock<IOrderHeaderRepository>();
            _orderDetailRepoMock = new Mock<IOrderDetailRepository>();
            _unitOfWorkMock = new Mock<IUnitOfWork>();
            _unitOfWorkMock.Setup(uow => uow.OrderHeader).Returns(_orderHeaderRepoMock.Object);
            _unitOfWorkMock.Setup(uow => uow.OrderDetail).Returns(_orderDetailRepoMock.Object);
            _controller = new OrderController(_unitOfWorkMock.Object);
        }

        public void Dispose()
        {
            StripeConfiguration.StripeClient = _originalStripeClient;
        }

        private void SetupOrderRepositories(List<OrderHeader> headers, List<OrderDetail> details)
        {
            _orderHeaderRepoMock
                .Setup(r => r.GetT(It.IsAny<Expression<Func<OrderHeader, bool>>>(), It.IsAny<string?>()))
                .Returns((Expression<Func<OrderHeader, bool>> predicate, string? _) =>
                    headers.FirstOrDefault(predicate.Compile())!);

            _orderDetailRepoMock
                .Setup(r => r.GetAll(It.IsAny<string?>()))
                .Returns(details);
        }

        [Fact]
        public void OrderDetails_ExistingOrderId_ReturnsHeaderAndFilteredDetails()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            var details = OrderDataset.GetOrderDetails();
            SetupOrderRepositories(headers, details);

            // Act
            var result = _controller.OrderDetails(1);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.OrderHeader);
            Assert.Equal(1, result.OrderHeader.Id);
            Assert.Equal("Ivan Petrenko", result.OrderHeader.ApplicationUser.Name);

            var detailList = result.OrderDetails.ToList();
            Assert.Equal(2, detailList.Count);
            Assert.All(detailList, d => Assert.Equal(1, d.OrderHeaderId));

            _orderHeaderRepoMock.Verify(
                r => r.GetT(It.IsAny<Expression<Func<OrderHeader, bool>>>(), "ApplicationUser"),
                Times.Once);
            _orderDetailRepoMock.Verify(r => r.GetAll("Product"), Times.Once);
        }

        [Fact]
        public void OrderDetails_OrderWithoutItems_ReturnsHeaderAndEmptyDetails()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            var details = OrderDataset.GetOrderDetails();
            SetupOrderRepositories(headers, details);

            // Act
            var result = _controller.OrderDetails(3);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.OrderHeader);
            Assert.Equal(3, result.OrderHeader.Id);
            Assert.Empty(result.OrderDetails);
        }

        [Fact]
        public void OrderDetails_NonExistentOrderId_ReturnsNullHeaderAndEmptyDetails()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            var details = OrderDataset.GetOrderDetails();
            SetupOrderRepositories(headers, details);

            // Act
            var result = _controller.OrderDetails(999);

            // Assert
            Assert.NotNull(result);
            Assert.Null(result.OrderHeader);
            Assert.Empty(result.OrderDetails);
        }

        [Theory]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(15)]
        public void SetToInProcess_ValidOrder_UpdatesStatusAndSaves(int orderId)
        {
            // Arrange
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = orderId } };

            // Act
            _controller.SetToInProcess(vm);

            // Assert
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(orderId, OrderStatus.StatusInProcess, null),
                Times.Once);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToInProcess_NullOrderHeader_ThrowsNullReferenceException()
        {
            // Arrange
            var vm = new OrderVM { OrderHeader = null! };

            // Act & Assert
            Assert.Throws<NullReferenceException>(() => _controller.SetToInProcess(vm));
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>()),
                Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Fact]
        public void SetToShipped_ExistingOrder_UpdatesShippingInfoAndSaves()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            SetupOrderRepositories(headers, OrderDataset.GetOrderDetails());
            var vm = new OrderVM
            {
                OrderHeader = new OrderHeader
                {
                    Id = 1,
                    Carrier = "Nova Poshta",
                    TrackingNumber = "20450012345678"
                }
            };
            var before = DateTime.Now;

            // Act
            _controller.SetToShipped(vm);
            var after = DateTime.Now;

            // Assert
            var updated = headers.First(h => h.Id == 1);
            Assert.Equal("Nova Poshta", updated.Carrier);
            Assert.Equal("20450012345678", updated.TrackingNumber);
            Assert.Equal(OrderStatus.StatusShipped, updated.OrderStatus);
            Assert.InRange(updated.DateOfShipping, before, after);

            _orderHeaderRepoMock.Verify(r => r.Update(updated), Times.Once);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToShipped_NonExistentOrder_ThrowsNullReferenceException()
        {
            // Arrange
            SetupOrderRepositories(OrderDataset.GetOrderHeaders(), OrderDataset.GetOrderDetails());
            var vm = new OrderVM
            {
                OrderHeader = new OrderHeader { Id = 999, Carrier = "Ukrposhta", TrackingNumber = "UP001" }
            };

            // Act & Assert
            Assert.Throws<NullReferenceException>(() => _controller.SetToShipped(vm));
            _orderHeaderRepoMock.Verify(r => r.Update(It.IsAny<OrderHeader>()), Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Theory]
        [InlineData(PaymentStatus.StatusPending)]
        [InlineData(PaymentStatus.StatusRejected)]
        [InlineData(PaymentStatus.StatusPaymentDelayed)]
        [InlineData(null)]
        public void SetToCancelOrder_NonApprovedPayment_CancelsWithoutRefund(string? paymentStatus)
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            headers[1].PaymentStatus = paymentStatus;
            SetupOrderRepositories(headers, OrderDataset.GetOrderDetails());

            var stripeClientMock = new Mock<IStripeClient>();
            StripeConfiguration.StripeClient = stripeClientMock.Object;

            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 2 } };

            // Act
            _controller.SetToCancelOrder(vm);

            // Assert
            stripeClientMock.Verify(
                c => c.RequestAsync<Refund>(
                    It.IsAny<HttpMethod>(),
                    It.IsAny<string>(),
                    It.IsAny<BaseOptions>(),
                    It.IsAny<RequestOptions>(),
                    It.IsAny<CancellationToken>()),
                Times.Never);
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(2, OrderStatus.StatusCancelled, null),
                Times.Once);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToCancelOrder_ApprovedPayment_CreatesStripeRefundAndCancels()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            SetupOrderRepositories(headers, OrderDataset.GetOrderDetails());

            RefundCreateOptions? capturedOptions = null;
            var stripeClientMock = new Mock<IStripeClient>();
            stripeClientMock
                .Setup(c => c.RequestAsync<Refund>(
                    HttpMethod.Post,
                    "/v1/refunds",
                    It.IsAny<BaseOptions>(),
                    It.IsAny<RequestOptions>(),
                    It.IsAny<CancellationToken>()))
                .Callback<HttpMethod, string, BaseOptions, RequestOptions, CancellationToken>(
                    (_, _, opts, _, _) => capturedOptions = opts as RefundCreateOptions)
                .ReturnsAsync(new Refund { Id = "re_test_001", Status = "succeeded" });

            StripeConfiguration.StripeClient = stripeClientMock.Object;
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 1 } };

            // Act
            _controller.SetToCancelOrder(vm);

            // Assert
            Assert.NotNull(capturedOptions);
            Assert.Equal(RefundReasons.RequestedByCustomer, capturedOptions!.Reason);
            Assert.Equal("pi_test_98765", capturedOptions.PaymentIntent);

            stripeClientMock.Verify(
                c => c.RequestAsync<Refund>(
                    HttpMethod.Post,
                    "/v1/refunds",
                    It.IsAny<BaseOptions>(),
                    It.IsAny<RequestOptions>(),
                    It.IsAny<CancellationToken>()),
                Times.Once);
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(1, OrderStatus.StatusCancelled, null),
                Times.Once);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Once);
        }

        [Fact]
        public void SetToCancelOrder_ApprovedPaymentStripeFailure_ThrowsAndDoesNotCancel()
        {
            // Arrange
            var headers = OrderDataset.GetOrderHeaders();
            SetupOrderRepositories(headers, OrderDataset.GetOrderDetails());

            var stripeClientMock = new Mock<IStripeClient>();
            stripeClientMock
                .Setup(c => c.RequestAsync<Refund>(
                    HttpMethod.Post,
                    "/v1/refunds",
                    It.IsAny<BaseOptions>(),
                    It.IsAny<RequestOptions>(),
                    It.IsAny<CancellationToken>()))
                .ThrowsAsync(new StripeException("Stripe API unavailable"));

            StripeConfiguration.StripeClient = stripeClientMock.Object;
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 1 } };

            // Act & Assert
            Assert.Throws<StripeException>(() => _controller.SetToCancelOrder(vm));
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>()),
                Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }

        [Fact]
        public void SetToCancelOrder_NonExistentOrder_ThrowsNullReferenceException()
        {
            // Arrange
            SetupOrderRepositories(OrderDataset.GetOrderHeaders(), OrderDataset.GetOrderDetails());
            var vm = new OrderVM { OrderHeader = new OrderHeader { Id = 999 } };

            // Act & Assert
            Assert.Throws<NullReferenceException>(() => _controller.SetToCancelOrder(vm));
            _orderHeaderRepoMock.Verify(
                r => r.UpdateStatus(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string?>()),
                Times.Never);
            _unitOfWorkMock.Verify(uow => uow.Save(), Times.Never);
        }
    }
}
