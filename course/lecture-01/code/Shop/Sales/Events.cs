using Shop.Common;

namespace Shop.Sales;

public sealed record OrderPlaced(
    OrderId Order, CustomerId Customer, Money Total, DateTimeOffset At) : IDomainEvent;

public sealed record OrderCancelled(OrderId Order, DateTimeOffset At) : IDomainEvent;
