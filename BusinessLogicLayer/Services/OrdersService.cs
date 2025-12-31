using AutoMapper;
using eCommerce.OrderMicroservice.BusinessLogicLayer.DTO;
using eCommerce.OrderMicroservice.BusinessLogicLayer.HttpClients;
using eCommerce.OrderMicroservice.BusinessLogicLayer.ServiceContracts;
using eCommerce.OrderMicroservice.DataAccessLayer.Entities;
using eCommerce.OrderMicroservice.DataAccessLayer.RepositoryContracts;
using FluentValidation;
using FluentValidation.Results;
using MongoDB.Driver;

namespace eCommerce.OrderMicroservice.BusinessLogicLayer.Services;

public class OrdersService:IOrdersService
{
    private readonly IOrdersRepository _ordersRepository;
    private readonly UsersMicroserviceClient _usersMicroserviceClient;
    private readonly ProductsMicroserviceClient _productsMicroserviceClient;
    private readonly IMapper _mapper;
    private readonly IValidator<OrderAddRequest> _orderAddRequest;
    private readonly IValidator<OrderItemAddRequest> _orderItemAddRequest;
    private readonly IValidator<OrderUpdateRequest> _orderUpdateRequest;
    private readonly IValidator<OrderItemUpdateRequest> _orderItemUpdateRequest;
    
    public OrdersService(IOrdersRepository ordersRepository,UsersMicroserviceClient usersMicroserviceClient,ProductsMicroserviceClient productsMicroserviceClient,IMapper mapper,IValidator<OrderAddRequest> orderAddRequest,IValidator<OrderItemAddRequest> orderItemAddRequest,IValidator<OrderUpdateRequest> orderUpdateRequest,IValidator<OrderItemUpdateRequest> orderItemUpdateRequest)
    {
        _ordersRepository=ordersRepository;
        _usersMicroserviceClient = usersMicroserviceClient;
        _productsMicroserviceClient = productsMicroserviceClient;
        _mapper=mapper;
        _orderAddRequest=orderAddRequest;
        _orderItemAddRequest=orderItemAddRequest;
        _orderUpdateRequest=orderUpdateRequest;
        _orderItemUpdateRequest=orderItemUpdateRequest;
    }

    public async Task<List<OrderResponse?>> GetOrders()
    {
        IEnumerable<Order?> orders = await _ordersRepository.GetOrders();
        IEnumerable<OrderResponse?> ordersResponse =_mapper.Map<IEnumerable<OrderResponse>>(orders);
        foreach (OrderResponse? orderResponse in ordersResponse)
        {
            if (orderResponse == null)
            {
                continue;
            }

            foreach (OrderItemResponse? orderItemResponse in orderResponse.OrderItems)
            {
                ProductDTO product=await _productsMicroserviceClient.GetProductByID(orderItemResponse.ProductId);
                if (product == null)
                {
                    continue;
                }
                _mapper.Map<ProductDTO, OrderItemResponse>(product,orderItemResponse);
                    
            }
            UserDTO? user=await _usersMicroserviceClient.GetUserByUserID(orderResponse.UserId);
            if (user != null)
            {
                _mapper.Map<UserDTO,OrderResponse>(user,orderResponse);
            }
        }
        return ordersResponse.ToList();
    }

    public async Task<List<OrderResponse?>> GetOrdersByCondition(FilterDefinition<Order> filter)
    {
        IEnumerable<Order?> orders = await _ordersRepository.GetOrdersByCondition(filter);
        IEnumerable<OrderResponse?> ordersResponse =_mapper.Map<IEnumerable<OrderResponse>>(orders);
        foreach (OrderResponse? orderResponse in ordersResponse)
        {
            if (orderResponse == null)
            {
                continue;
            }

            foreach (OrderItemResponse? orderItemResponse in orderResponse.OrderItems)
            {
                ProductDTO product=await _productsMicroserviceClient.GetProductByID(orderItemResponse.ProductId);
                if (product == null)
                {
                    continue;
                }
                _mapper.Map<ProductDTO, OrderItemResponse>(product,orderItemResponse);
                    
            }
            UserDTO? user=await _usersMicroserviceClient.GetUserByUserID(orderResponse.UserId);
            if (user != null)
            {
                _mapper.Map<UserDTO,OrderResponse>(user,orderResponse);
            }
        }
        return ordersResponse.ToList();
    }

    public async Task<OrderResponse?> GetOrderByCondition(FilterDefinition<Order> filter)
    {
       Order? order= await _ordersRepository.GetOrderByCondition(filter);
       if (order == null)
       {
           return null;
       }
       OrderResponse? orderResponse = _mapper.Map<OrderResponse?>(order);
       if (orderResponse != null)
       {
           foreach (OrderItemResponse orderItemResponse in orderResponse.OrderItems)
           {
               ProductDTO? product = await _productsMicroserviceClient.GetProductByID(orderItemResponse.ProductId);
               if (product == null)
               {
                   continue;
               }

               _mapper.Map<ProductDTO, OrderItemResponse>(product, orderItemResponse);

           }
           UserDTO? user=await _usersMicroserviceClient.GetUserByUserID(orderResponse.UserId);
           if (user != null)
           {
               _mapper.Map<UserDTO,OrderResponse>(user,orderResponse);
           }
       }
       

       return orderResponse;
       
    }

    public async Task<OrderResponse?> AddOrder(OrderAddRequest orderAddRequest)
    {
        if (orderAddRequest == null)
        {
            throw new ArgumentNullException(nameof(orderAddRequest));
        }

        ValidationResult orderAddRequestValidationResult = await _orderAddRequest.ValidateAsync(orderAddRequest);
        if (!orderAddRequestValidationResult.IsValid)
        {
            string errors=string.Join(", ",orderAddRequestValidationResult.Errors.Select(temp=>temp.ErrorMessage));
            throw new ArgumentException(errors);
        }
        List<ProductDTO?> products=new List<ProductDTO>(); 
        foreach (OrderItemAddRequest orderItemAddRequest in orderAddRequest.OrderItems)
        {
            ValidationResult orderItemAddRequestValidationResult = await _orderItemAddRequest.ValidateAsync(orderItemAddRequest);
            if (!orderItemAddRequestValidationResult.IsValid)
            {
                string errors=string.Join(", ",orderAddRequestValidationResult.Errors.Select(temp=>temp.ErrorMessage));
                throw new ArgumentException(errors);
            }
            ProductDTO? product=await _productsMicroserviceClient.GetProductByID(orderItemAddRequest.ProductId);
            if (product == null)
            {
                throw new ArgumentException("Product not found");
            }
            products.Add(product);
        }
        //Add logic for checking if UserId exissts in users microservice
        
        UserDTO? user=await  _usersMicroserviceClient.GetUserByUserID(orderAddRequest.UserId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }
        
        
        Order orderInput=_mapper.Map<Order>(orderAddRequest);
        
        //GenerateValues
        foreach (OrderItem orderItem in orderInput.OrderItems)
        {
            orderItem.TotalPrice=orderItem.Quantity*orderItem.UnitPrice;
        }
        orderInput.TotalBill=orderInput.OrderItems.Sum(temp=>temp.TotalPrice);
        Order? addedOrder=await _ordersRepository.AddOrder(orderInput);
        if (addedOrder == null)
        {
            return null;
        }
        OrderResponse orderResponse=_mapper.Map<OrderResponse>(addedOrder);
        if (orderResponse != null)
        {
            foreach (OrderItemResponse orderItemResponse in orderResponse.OrderItems)
            {
                ProductDTO? product = products.Where(temp=>temp.ProductId == orderItemResponse.ProductId).FirstOrDefault();
                if (product == null)
                {
                    continue;
                }

                _mapper.Map<ProductDTO, OrderItemResponse>(product, orderItemResponse);

            }
            if (user != null)
            {
                _mapper.Map<UserDTO,OrderResponse>(user,orderResponse);
            }
        }
        
        return orderResponse;
    }

    public async Task<OrderResponse?> UpdateOrder(OrderUpdateRequest orderUpdateRequest)
    {
        if (orderUpdateRequest == null)
        {
            throw new ArgumentNullException(nameof(orderUpdateRequest));
        }

        ValidationResult orderUpdateRequestValidationResult = await _orderUpdateRequest.ValidateAsync(orderUpdateRequest);
        if (!orderUpdateRequestValidationResult.IsValid)
        {
            string errors=string.Join(", ",orderUpdateRequestValidationResult.Errors.Select(temp=>temp.ErrorMessage));
            throw new ArgumentException(errors);
        }
        List<ProductDTO?> products=new List<ProductDTO>();
        foreach (OrderItemUpdateRequest orderItemUpdateRequest in orderUpdateRequest.OrderItems)
        {
            ValidationResult orderItemUpdateRequestValidationResult = await _orderItemUpdateRequest.ValidateAsync(orderItemUpdateRequest);
            if (!orderItemUpdateRequestValidationResult.IsValid)
            {
                string errors=string.Join(", ",orderItemUpdateRequestValidationResult.Errors.Select(temp=>temp.ErrorMessage));
                throw new ArgumentException(errors);
            }
            ProductDTO? product=await _productsMicroserviceClient.GetProductByID(orderItemUpdateRequest.ProductId);
            if (product == null)
            {
                throw new ArgumentException("Product not found");
            }
            products.Add(product);
        }
        
        //Add logic for checking if UserId exissts in users microservice
        UserDTO? user=await  _usersMicroserviceClient.GetUserByUserID(orderUpdateRequest.UserId);
        if (user == null)
        {
            throw new ArgumentException("User not found");
        }
        Order orderInput=_mapper.Map<Order>(orderUpdateRequest);
        
        //GenerateValues
        foreach (OrderItem orderItem in orderInput.OrderItems)
        {
            orderItem.TotalPrice=orderItem.Quantity*orderItem.UnitPrice;
        }
        orderInput.TotalBill=orderInput.OrderItems.Sum(temp=>temp.TotalPrice);
        Order? updatedOrder=await _ordersRepository.UpdateOrder(orderInput);
        if (updatedOrder == null)
        {
            return null;
        }
        OrderResponse orderResponse=_mapper.Map<OrderResponse>(updatedOrder);
        if (orderResponse != null)
        {
            foreach (OrderItemResponse orderItemResponse in orderResponse.OrderItems)
            {
                ProductDTO? product = products.Where(temp=>temp.ProductId == orderItemResponse.ProductId).FirstOrDefault();
                if (product == null)
                {
                    continue;
                }

                _mapper.Map<ProductDTO, OrderItemResponse>(product, orderItemResponse);

            }
            if (user != null)
            {
                _mapper.Map<UserDTO,OrderResponse>(user,orderResponse);
            }
        }
        return orderResponse;
    }

    public async Task<bool> DeleteOrder(Guid orderID)
    {
        FilterDefinition<Order> filter= Builders<Order>.Filter.Eq(temp=>temp.OrderID,orderID);
        Order? existingOrder = await _ordersRepository.GetOrderByCondition(filter);
        if (existingOrder == null)
        {
            return false;
        }
        bool isDeleted=await _ordersRepository.DeleteOrder(orderID);
        return isDeleted;
    }
}