using System.Net.Http.Json;
using System.Text.Json;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Polly.CircuitBreaker;
using Polly.Timeout;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.HttpClients;

public class UsersMicroserviceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<UsersMicroserviceClient>  _logger;
    private readonly IDistributedCache _distributedCache;
    public UsersMicroserviceClient(HttpClient httpClient,ILogger <UsersMicroserviceClient> logger,IDistributedCache distributedCache)
    {
        _httpClient = httpClient;
        _logger = logger;
        _distributedCache = distributedCache;
    }

    public async Task<UserDTO?> GetUserByUserID(Guid userID)
    {
        string cacheKey = $"user:{userID}";
        string? cachedUser = await _distributedCache.GetStringAsync(cacheKey);
        if (cachedUser != null)
        {
            UserDTO? user = JsonSerializer.Deserialize<UserDTO>(cachedUser);
            return user;
        }
        HttpResponseMessage responseMessage = await _httpClient.GetAsync($"/gateway/Users/{userID}");
        try
        {
            if (!responseMessage.IsSuccessStatusCode)
            {
                if (responseMessage.StatusCode == System.Net.HttpStatusCode.NotFound)
                {
                    return null;
                }
                else if (responseMessage.StatusCode == System.Net.HttpStatusCode.BadRequest)
                {
                    throw new HttpRequestException("Bad request", null, System.Net.HttpStatusCode.BadRequest);
                }
                else
                {
                    //throw new HttpRequestException($"Http request failed with status code {responseMessage.StatusCode}");
                    return new UserDTO
                    (
                        PersonName: "Temporarily Unavailable",
                        Email: "temporarilyunavailable",
                        Gender: "temporarilyunavailable",
                        UserID: Guid.Empty
                    );
                }
            }

            UserDTO? user = await responseMessage.Content.ReadFromJsonAsync<UserDTO>();
            if (user == null)
            {
                throw new ArgumentException("Invalid userID");
            }

            string userJson = JsonSerializer.Serialize(user);
            DistributedCacheEntryOptions options = new DistributedCacheEntryOptions()
                .SetAbsoluteExpiration(DateTimeOffset.UtcNow.AddMinutes(5))
                .SetSlidingExpiration(TimeSpan.FromMinutes(3));
            string cacheKeyToWrite = $"user:{userID}";
            await _distributedCache.SetStringAsync(cacheKeyToWrite, userJson, options);
            return user;
        }
        catch (BrokenCircuitException ex)
        {
            _logger.LogError(ex,"Request failed and dummy data sent ");
            return new UserDTO
            (
                PersonName: "Temporarily Unavailable",
                Email: "temporarilyunavailable",
                Gender: "temporarilyunavailable",
                UserID: Guid.Empty
            );
        }
        catch (TimeoutRejectedException ex)
        {
            _logger.LogError(ex,"Request failed due to timeout and dummy data sent ");
            return new UserDTO
            (
                PersonName: "Temporarily Unavailable(Timeout)",
                Email: "temporarilyunavailable(Timeout)",
                Gender: "temporarilyunavailable(Timeout)",
                UserID: Guid.Empty
            );
        }
    }
}