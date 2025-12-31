using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using eCommerce.OrderMicroservice.BusinessLogicLayer.ServiceContracts;
using eCommerce.OrderMicroservice.DataAccessLayer.Entities;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace OrdersMicroservice.API.ApiControllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class OrdersController : ControllerBase
    {
        private readonly IOrdersService _ordersService;

        public OrdersController(IOrdersService ordersService)
        {
            _ordersService = ordersService;
        }

        [HttpGet]
        public async Task<IEnumerable<OrderResponse>> Get()
        {
           List<OrderResponse?> orders=await _ordersService.GetOrders();
           return orders;
        }
        
        [HttpGet("search/orderid/{orderId}")]
        public async Task<OrderResponse?> GetOrderByOrderId(Guid orderId)
        {
            FilterDefinition<Order> filter=Builders<Order>.Filter.Eq(temp=>temp.OrderID,orderId);
            OrderResponse? order=await _ordersService.GetOrderByCondition(filter);
            return order;
        }
        
        [HttpGet("search/productid/{productId}")]
        public async Task<IEnumerable<OrderResponse?>> GetOrdersByProductId(Guid productId)
        {
            FilterDefinition<Order> filter=Builders<Order>.Filter.ElemMatch(temp=>temp.OrderItems,Builders<OrderItem>.Filter.Eq(tempProduct=>tempProduct.ProductID,productId));
            List<OrderResponse?> orders=await _ordersService.GetOrdersByCondition(filter);
            return orders;
        }
        
        [HttpGet("search/orderDate/{orderDate}")]
        public async Task<IEnumerable<OrderResponse?>> GetOrdersByOrderDate(DateTime orderDate)
        {
            FilterDefinition<Order> filter=Builders<Order>.Filter.Eq(temp=>temp.OrderDate.ToString("yyyy-mm-dd"),orderDate.ToString("yyyy-mm-dd"));
            List<OrderResponse?> orders=await _ordersService.GetOrdersByCondition(filter);
            return orders;
        }
        
        [HttpGet("search/userid/{userId}")]
        public async Task<IEnumerable<OrderResponse?>> GetOrdersByUserId(Guid userId)
        {
            FilterDefinition<Order> filter=Builders<Order>.Filter.Eq(temp=>temp.UserID,userId);
            List<OrderResponse?> orders=await _ordersService.GetOrdersByCondition(filter);
            return orders;
        }

        [HttpPost]
        public async Task<IActionResult> Post(OrderAddRequest orderAddRequest)
        {
            if (orderAddRequest == null)
            {
                return BadRequest("Invalid Order Data");
            }
            OrderResponse? orderResponse=await _ordersService.AddOrder(orderAddRequest);
            if (orderResponse == null)
            {
                return Problem("Error in adding product");
            }
            return Created($"api/Orders/search/orderid/{orderResponse?.OrderId}", orderResponse);
        }
        
        [HttpPut("{orderId}")]
        public async Task<IActionResult> Put(Guid orderId,OrderUpdateRequest orderUpdateRequest)
        {
            if (orderUpdateRequest == null)
            {
                return BadRequest("Invalid Order Data");
            }

            if (orderId != orderUpdateRequest.OrderId)
            {
                return BadRequest("Order ID is not matching with Order ID in object");
            }
            OrderResponse? orderResponse=await _ordersService.UpdateOrder(orderUpdateRequest);
            if (orderResponse == null)
            {
                return Problem("Error in updating product");
            }
            return Ok(orderResponse);
        }
        
        [HttpDelete("{orderId}")]
        public async Task<IActionResult>Delete(Guid orderId)
        {
            if (orderId == Guid.Empty)
            {
                return BadRequest("Invalid Order Data");
            }
            
            bool deleteResponse=await _ordersService.DeleteOrder(orderId);
            if (deleteResponse == false)
            {
                return Problem("Error in deleting product");
            }
            return Ok(deleteResponse);
        }
    }
}