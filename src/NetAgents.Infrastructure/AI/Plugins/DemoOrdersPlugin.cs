using System.ComponentModel;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace NetAgents.Infrastructure.AI.Plugins;

/// <summary>
/// Agent tool for demo order operations. Provides direct in-process access to the order store
/// so the agent does not need to know the API's base URL or port.
/// </summary>
public sealed class DemoOrdersPlugin(DemoOrderStore store, ILogger<DemoOrdersPlugin> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Fetches a demo order by ID.
    /// </summary>
    [Description("Gets a demo order by ID. Returns the order total, current shipping tier, and status. Always call this before deciding on upgrade eligibility.")]
    public Task<string> GetOrderAsync(
        [Description("The numeric order ID to fetch.")] int orderId)
    {
        logger.LogInformation("[Tool:order-get] OrderId={OrderId}", orderId);

        var order = store.GetById(orderId);
        if (order is null)
        {
            logger.LogInformation("[Tool:order-get] OrderId={OrderId} not found", orderId);
            return Task.FromResult(JsonSerializer.Serialize(
                new { success = false, error = $"Order {orderId} not found." }, JsonOptions));
        }

        logger.LogInformation(
            "[Tool:order-get] OrderId={OrderId} | Total={Total} ShippingTier={Tier} Status={Status}",
            orderId, order.Total, order.ShippingTier, order.Status);

        return Task.FromResult(JsonSerializer.Serialize(
            new { success = true, order }, JsonOptions));
    }

    /// <summary>
    /// Updates the shipping tier for a demo order.
    /// </summary>
    [Description("Updates the shipping tier for a demo order. Only call this after confirming the order total meets the eligibility threshold. Use 'expedited' or 'standard'.")]
    public Task<string> UpdateShippingTierAsync(
        [Description("The numeric order ID to update.")] int orderId,
        [Description("The new shipping tier: 'expedited' or 'standard'.")] string shippingTier)
    {
        logger.LogInformation("[Tool:order-update-shipping] OrderId={OrderId} Tier={Tier}", orderId, shippingTier);

        var updated = store.UpdateShippingTier(orderId, shippingTier);
        if (updated is null)
        {
            logger.LogInformation("[Tool:order-update-shipping] OrderId={OrderId} not found", orderId);
            return Task.FromResult(JsonSerializer.Serialize(
                new { success = false, error = $"Order {orderId} not found." }, JsonOptions));
        }

        logger.LogInformation(
            "[Tool:order-update-shipping] OrderId={OrderId} | updated to {Tier}",
            orderId, shippingTier);

        return Task.FromResult(JsonSerializer.Serialize(
            new { success = true, order = updated }, JsonOptions));
    }
}
