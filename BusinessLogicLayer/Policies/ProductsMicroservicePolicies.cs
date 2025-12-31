using System.Text;
using System.Text.Json;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.Bulkhead;
using Polly.Fallback;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Policies;

public class ProductsMicroservicePolicies:IProductsMicroservicePolicies
{
    private readonly ILogger<ProductsMicroservicePolicies> _logger;

    public ProductsMicroservicePolicies(ILogger<ProductsMicroservicePolicies> logger)
    {
        _logger = logger;
    }
    public IAsyncPolicy<HttpResponseMessage> GetFallbackPolicy()
    {
        AsyncFallbackPolicy<HttpResponseMessage> policy=Policy.HandleResult<HttpResponseMessage>(r => !r.IsSuccessStatusCode)
            .FallbackAsync(async (context) =>
            {
                _logger.LogWarning("Fallback triggered: The request failed, returning dummy data");
                ProductDTO product = new ProductDTO(
                    ProductId: Guid.Empty, ProductName: "Temporaraily unavailable(fallback)",
                    Category: "Temporaraily unavailable(fallback)", UnitPrice: 0, QuantityInStock: 0);
                var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
                {
                    Content = new StringContent(JsonSerializer.Serialize(product), Encoding.UTF8, "application/json")
                };
                return response;
            });
        return policy;
    }

    public IAsyncPolicy<HttpResponseMessage> GetBulkheadIsolationPolicy()
    {
        AsyncBulkheadPolicy<HttpResponseMessage> policy= Policy.BulkheadAsync<HttpResponseMessage>(
            maxParallelization: 2,
            maxQueuingActions: 40,
            onBulkheadRejectedAsync: (context) =>
            {
                _logger.LogWarning(
                    "Bulkhead Isolation triggered. Can't send any more requests since the queue is full");
                throw new BulkheadRejectedException("Bulkhead queue is full");
            });
        return policy;
    }
}