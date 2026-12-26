using Ordering.Domain.AggregatesModel.OrderAggregate;
using Ordering.Domain.Exceptions;

namespace Ordering.UnitTests;

public sealed class OrderAggregateTests
{
    private static Address ValidAddress => new("123 Main St", "Hong Kong", "China", "999077");

    private static Order CreateSubmittedOrder() => new("buyer-123", ValidAddress);

    // -------------------------------------------------------------------------
    // 1. Construction Invariants
    // -------------------------------------------------------------------------

    [Fact]
    public void Constructor_WithValidData_SetsInitialSubmittedState()
    {
        var order = CreateSubmittedOrder();

        Assert.Equal("buyer-123", order.BuyerId);
        Assert.Equal(ValidAddress, order.Address);
        Assert.Equal(OrderStatus.Submitted, order.Status);
        Assert.Empty(order.OrderItems);
        Assert.Equal(0m, order.GetTotal());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_WithInvalidBuyerId_ThrowsDomainException(string invalidBuyerId)
    {
        Assert.Throws<OrderingDomainException>(() => new Order(invalidBuyerId, ValidAddress));
    }

    [Fact]
    public void Constructor_WithNullAddress_ThrowsDomainException()
    {
        Assert.Throws<OrderingDomainException>(() => new Order("buyer-123", null!));
    }

    // -------------------------------------------------------------------------
    // 2. Order Item & Total Calculation Invariants
    // -------------------------------------------------------------------------

    [Fact]
    public void AddOrderItem_WithSameProductId_MergesUnitsInsteadOfDuplicating()
    {
        var order = CreateSubmittedOrder();

        order.AddOrderItem(productId: 1, "Mechanical Keyboard", unitPrice: 100m, units: 2);
        order.AddOrderItem(productId: 1, "Mechanical Keyboard", unitPrice: 100m, units: 3);

        var item = Assert.Single(order.OrderItems);
        Assert.Equal(5, item.Units);
        Assert.Equal(500m, order.GetTotal());
    }

    [Theory]
    [InlineData(0, 10.0)]
    [InlineData(-2, 10.0)]
    [InlineData(1, 0.0)]
    [InlineData(1, -5.0)]
    public void AddOrderItem_WithInvalidUnitsOrPrice_ThrowsDomainException(int units, decimal price)
    {
        var order = CreateSubmittedOrder();

        Assert.Throws<OrderingDomainException>(() =>
            order.AddOrderItem(productId: 1, "Mouse", price, units));
    }

    [Fact]
    public void AddOrderItem_WhenOrderIsAlreadyPaid_ThrowsDomainException()
    {
        var order = CreateSubmittedOrder();
        order.AddOrderItem(1, "Keyboard", 100m, 1);
        order.MarkAsPaid();

        Assert.Throws<OrderingDomainException>(() =>
            order.AddOrderItem(2, "Mouse", 50m, 1));
    }

    // -------------------------------------------------------------------------
    // 3. Valid & Illegal State Machine Transitions
    // -------------------------------------------------------------------------

    [Fact]
    public void HappyPath_SubmittedToPaidToShipped_Succeeds()
    {
        var order = CreateSubmittedOrder();

        order.MarkAsPaid();
        Assert.Equal(OrderStatus.Paid, order.Status);

        order.MarkAsShipped();
        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void MarkAsShipped_BeforePaid_ThrowsDomainException()
    {
        var order = CreateSubmittedOrder();

        var ex = Assert.Throws<OrderingDomainException>(() => order.MarkAsShipped());
        Assert.Contains("Paid", ex.Message);
    }

    [Fact]
    public void MarkAsPaid_WhenAlreadyCancelled_ThrowsDomainException()
    {
        var order = CreateSubmittedOrder();
        order.Cancel();

        Assert.Throws<OrderingDomainException>(() => order.MarkAsPaid());
    }

    [Fact]
    public void Cancel_WhenSubmittedOrPaid_Succeeds()
    {
        var submitted = CreateSubmittedOrder();
        submitted.Cancel();
        Assert.Equal(OrderStatus.Cancelled, submitted.Status);

        var paid = CreateSubmittedOrder();
        paid.MarkAsPaid();
        paid.Cancel();
        Assert.Equal(OrderStatus.Cancelled, paid.Status);
    }

    [Fact]
    public void Cancel_WhenAlreadyShipped_ThrowsDomainException()
    {
        var order = CreateSubmittedOrder();
        order.MarkAsPaid();
        order.MarkAsShipped();

        var ex = Assert.Throws<OrderingDomainException>(() => order.Cancel());
        Assert.Contains("Shipped", ex.Message);
    }

    [Fact]
    public void Cancel_WhenAlreadyCancelled_ThrowsDomainException()
    {
        var order = CreateSubmittedOrder();
        order.Cancel();

        Assert.Throws<OrderingDomainException>(() => order.Cancel());
    }
}
