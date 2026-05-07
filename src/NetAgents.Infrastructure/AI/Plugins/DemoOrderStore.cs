using System.Collections.Concurrent;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// In-memory order store used by the demo orders plugin.
/// Pre-seeded with two orders: one that qualifies for expedited shipping, one that does not.
/// </summary>
public sealed class DemoOrderStore
{
    private readonly ConcurrentDictionary<int, DemoOrder> _orders = new(
        [
            KeyValuePair.Create(1001, new DemoOrder(1001, "customer-A", 250.00m, "standard", "processing")),
            KeyValuePair.Create(1002, new DemoOrder(1002, "customer-B",  45.00m, "standard", "processing"))
        ]);

    public DemoOrder? GetById(int id) =>
        _orders.TryGetValue(id, out var order) ? order : null;

    public DemoOrder? UpdateShippingTier(int id, string shippingTier)
    {
        if (!_orders.TryGetValue(id, out var existing)) return null;
        var updated = existing with { ShippingTier = shippingTier };
        _orders[id] = updated;
        return updated;
    }
}

/// <summary>
/// Represents a demo order.
/// </summary>
public sealed record DemoOrder(int Id, string CustomerId, decimal Total, string ShippingTier, string Status);
