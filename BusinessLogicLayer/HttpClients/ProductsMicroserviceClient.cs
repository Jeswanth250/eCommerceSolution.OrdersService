using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Polly.Bulkhead;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.HttpClients;

public class ProductsMicroserviceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProductsMicroserviceClient> _logger;
    private readonly IDistributedCache _distributedCache;
    public ProductsMicroserviceClient(HttpClient httpClient,ILogger<ProductsMicroserviceClient> logger,IDistributedCache distributedCache)
    {
        _httpClient = httpClient;
        _logger = logger;
        _distributedCache = distributedCache;
    }

    public async Task<ProductDTO> GetProductByID(Guid productID)
    {
        try
        {
            string cacheKey=$"product:{productID}";
            string? cachedProduct=await _distributedCache.GetStringAsync(cacheKey);
            if (cachedProduct != null)
            {
                ProductDTO? prductFromCache =JsonSerializer.Deserialize<ProductDTO>(cachedProduct);
                return prductFromCache;
            }
            HttpResponseMessage responseMessage =
                await _httpClient.GetAsync($"/gateway/Products/search/product-id/{productID}");
            if (!responseMessage.IsSuccessStatusCode)
            {
                if(responseMessage.StatusCode == System.Net.HttpStatusCode.ServiceUnavailable)
                {
                    ProductDTO? productFromFallBack = await responseMessage.Content.ReadFromJsonAsync<ProductDTO>();
                    if (productFromFallBack == null)
                    {
                        throw new NotImplementedException("Fall back policy was not implemented");
                    }
                    return productFromFallBack;
                }
                else if (responseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                else if (responseMessage.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    throw new HttpRequestException("Bad request", null, System.Net.HttpStatusCode.BadRequest);
                }
                else
                {
                    throw new HttpRequestException(
                        $"Http request failed with status code {responseMessage.StatusCode}");
                }
            }

            ProductDTO? product = await responseMessage.Content.ReadFromJsonAsync<ProductDTO>();
            if (product == null)
            {
                throw new ArgumentException("Invalid productID");
            }
            string productJson=JsonSerializer.Serialize(product);
            DistributedCacheEntryOptions options =
                new DistributedCacheEntryOptions().SetAbsoluteExpiration(TimeSpan.FromSeconds(300));
            string cacheKeyToWrite=$"product:{productID}";
            await _distributedCache.SetStringAsync(cacheKeyToWrite, productJson, options);
            return product;
        }
        catch (BulkheadRejectedException ex)
        {
            _logger.LogError(ex,"Bulkhead isolation blocks the request since the request queue is full");
            return new ProductDTO(
                ProductId: Guid.NewGuid(), ProductName: "temp unavailable(bulkhead)",
                Category: "temp unavailable(bulkhead)", UnitPrice: 0, QuantityInStock: 0);
        }
        
    }
}