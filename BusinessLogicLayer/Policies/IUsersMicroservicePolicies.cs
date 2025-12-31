using Polly;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Policies;

public interface IUsersMicroservicePolicies
{

    IAsyncPolicy<HttpResponseMessage> GetCombinedPolicy();
}