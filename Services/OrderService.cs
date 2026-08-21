using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using KeervaBotonics.API.Data;
using KeervaBotonics.API.Models;
using KeervaBotonics.API.DTOs;
using KeervaBotonics.API.DTOs.Requests;
using KeervaBotonics.API.DTOs.Responses;
using KeervaBotonics.API.Helpers;
using KeervaBotonics.API.Services.Interfaces;

namespace KeervaBotonics.API.Services
{
    public class OrderService : IOrderService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<OrderService> _logger;
        private readonly IEmailService _emailService;
        private readonly IWhatsAppService _whatsAppService;
        private readonly IPaymentService _paymentService;

        public OrderService(AppDbContext context, ILogger<OrderService> logger, IEmailService emailService, IWhatsAppService whatsAppService, IPaymentService paymentService)
        {
            _context = context;
            _logger = logger;
            _emailService = emailService;
            _whatsAppService = whatsAppService;
            _paymentService = paymentService;
        }

        public async Task<OrderDto> PlaceOrderAsync(PlaceOrderRequest request)
        {
            // Serializable isolation so two concurrent checkouts can't both read the same
            // stock/order-number state and both proceed as if they were first.
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                var result = await PlaceOrderInternalAsync(request, signatureAlreadyVerified: false);
                await transaction.CommitAsync();
                return result;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<OrderDto?> CreateOrderFromWebhookAsync(string razorpayOrderId, string razorpayPaymentId, Dictionary<string, string> notes)
        {
            using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            try
            {
                if (await _context.Orders.AnyAsync(o => o.RazorpayOrderId == razorpayOrderId))
                {
                    // Already created via the client-driven checkout path - nothing to do.
                    await transaction.RollbackAsync();
                    return null;
                }

                var request = BuildRequestFromWebhookNotes(razorpayOrderId, razorpayPaymentId, notes);
                var result = await PlaceOrderInternalAsync(request, signatureAlreadyVerified: true);
                await transaction.CommitAsync();
                return result;
            }
            catch (DbUpdateException ex)
            {
                // Race with the client-driven path slipping past the pre-check above -
                // the unique index on RazorpayOrderId caught it. Benign duplicate.
                _logger.LogWarning(ex, "Webhook order creation for Razorpay order {RazorpayOrderId} hit a duplicate-key race with the client checkout path", razorpayOrderId);
                await transaction.RollbackAsync();
                return null;
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private static PlaceOrderRequest BuildRequestFromWebhookNotes(string razorpayOrderId, string razorpayPaymentId, Dictionary<string, string> notes)
        {
            var items = (notes.GetValueOrDefault("items") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(pair =>
                {
                    var parts = pair.Split(':');
                    return new OrderItemRequest
                    {
                        ProductId = int.Parse(parts[0]),
                        Quantity = int.Parse(parts[1])
                    };
                })
                .ToList();

            return new PlaceOrderRequest
            {
                Customer = new CustomerDetailsRequest
                {
                    FullName = notes.GetValueOrDefault("fullName") ?? string.Empty,
                    PhoneNumber = notes.GetValueOrDefault("phoneNumber") ?? string.Empty,
                    Email = notes.GetValueOrDefault("email"),
                    AddressLine1 = notes.GetValueOrDefault("addressLine1") ?? string.Empty,
                    AddressLine2 = notes.GetValueOrDefault("addressLine2"),
                    City = notes.GetValueOrDefault("city") ?? string.Empty,
                    State = notes.GetValueOrDefault("state") ?? string.Empty,
                    Pincode = notes.GetValueOrDefault("pincode") ?? string.Empty
                },
                Items = items,
                PaymentMethod = "Razorpay",
                RazorpayOrderId = razorpayOrderId,
                RazorpayPaymentId = razorpayPaymentId,
                RazorpaySignature = null
            };
        }

        private async Task<OrderDto> PlaceOrderInternalAsync(PlaceOrderRequest request, bool signatureAlreadyVerified)
        {
            // Validate all products exist and are available
            var productIds = request.Items.Select(i => i.ProductId).ToList();
            var products = await _context.Products
                .Where(p => productIds.Contains(p.ProductId))
                .ToListAsync();

            foreach (var item in request.Items)
            {
                var product = products.FirstOrDefault(p => p.ProductId == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"Product with ID {item.ProductId} not found");

                if (!product.IsActive || product.IsDeleted)
                    throw new InvalidOperationException($"Product {product.Name} is not available");

                if (item.Quantity > product.StockQuantity)
                    throw new InvalidOperationException($"Insufficient stock for {product.Name}");
            }

            var isOnlinePayment = request.PaymentMethod == "Razorpay";
            if (isOnlinePayment && !signatureAlreadyVerified)
            {
                var verified = _paymentService.VerifySignature(
                    request.RazorpayOrderId ?? string.Empty,
                    request.RazorpayPaymentId ?? string.Empty,
                    request.RazorpaySignature ?? string.Empty);

                if (!verified)
                    throw new InvalidOperationException("Payment verification failed. Please contact support.");
            }

            // Find or create customer
            var customer = await _context.Customers.FirstOrDefaultAsync(c => c.PhoneNumber == request.Customer.PhoneNumber);
            
            if (customer != null)
            {
                // Update customer with latest details
                customer.FullName = request.Customer.FullName;
                customer.Email = request.Customer.Email;
                customer.AddressLine1 = request.Customer.AddressLine1;
                customer.AddressLine2 = request.Customer.AddressLine2;
                customer.City = request.Customer.City;
                customer.State = request.Customer.State;
                customer.Pincode = request.Customer.Pincode;
                customer.UpdatedAt = DateTime.UtcNow;
                _context.Customers.Update(customer);
            }
            else
            {
                customer = new Customer
                {
                    FullName = request.Customer.FullName,
                    PhoneNumber = request.Customer.PhoneNumber,
                    Email = request.Customer.Email,
                    AddressLine1 = request.Customer.AddressLine1,
                    AddressLine2 = request.Customer.AddressLine2,
                    City = request.Customer.City,
                    State = request.Customer.State,
                    Pincode = request.Customer.Pincode
                };
                _context.Customers.Add(customer);
            }

            await _context.SaveChangesAsync();

            // Create order
            decimal totalAmount = 0;
            var orderItems = new List<OrderItem>();

            foreach (var item in request.Items)
            {
                var product = products.First(p => p.ProductId == item.ProductId);
                var lineTotal = product.Price * item.Quantity;
                totalAmount += lineTotal;

                orderItems.Add(new OrderItem
                {
                    ProductId = item.ProductId,
                    ProductNameSnapshot = product.Name,
                    UnitPrice = product.Price,
                    Quantity = item.Quantity,
                    LineTotal = lineTotal
                });

                product.StockQuantity -= item.Quantity;
                if (product.StockQuantity < 0)
                    throw new InvalidOperationException($"Insufficient stock for {product.Name}");
            }

            // Generate order number
            var lastOrder = await _context.Orders
                .Where(o => o.OrderedAt.Year == DateTime.UtcNow.Year)
                .OrderByDescending(o => o.OrderId)
                .FirstOrDefaultAsync();

            var sequenceNumber = (lastOrder == null ? 1 : int.Parse(lastOrder.OrderNumber.Substring(8)) + 1);
            var orderNumber = OrderNumberGenerator.GenerateOrderNumber(sequenceNumber);

            // Snapshot address as JSON
            var addressSnapshot = JsonSerializer.Serialize(new
            {
                request.Customer.AddressLine1,
                request.Customer.AddressLine2,
                request.Customer.City,
                request.Customer.State,
                request.Customer.Pincode
            });

            var order = new Order
            {
                OrderNumber = orderNumber,
                CustomerId = customer.CustomerId,
                TotalAmount = totalAmount,
                Status = OrderStatus.New,
                PaymentMethod = isOnlinePayment ? PaymentMethod.Razorpay : PaymentMethod.COD,
                PaymentStatus = isOnlinePayment ? PaymentStatus.Paid : PaymentStatus.Pending,
                RazorpayOrderId = isOnlinePayment ? request.RazorpayOrderId : null,
                RazorpayPaymentId = isOnlinePayment ? request.RazorpayPaymentId : null,
                RazorpaySignature = isOnlinePayment ? request.RazorpaySignature : null,
                DeliveryAddressSnapshot = addressSnapshot,
                OrderItems = orderItems
            };

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Log status change
            var statusLog = new OrderStatusLog
            {
                OrderId = order.OrderId,
                FromStatus = null,
                ToStatus = OrderStatus.New,
                ChangedBy = "System",
                Notes = "Order created"
            };

            _context.OrderStatusLogs.Add(statusLog);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Order placed: {orderNumber} for customer {customer.FullName}");

            // Send notifications (fire and forget - don't wait for them)
            var itemsDescription = orderItems.Select(oi => $"{oi.ProductNameSnapshot} x{oi.Quantity}").ToList();
            
            #pragma warning disable CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed
            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                _emailService.SendOrderConfirmationAsync(customer.Email, customer.FullName, orderNumber, totalAmount, itemsDescription);
            }

            if (!string.IsNullOrWhiteSpace(customer.PhoneNumber))
            {
                _whatsAppService.SendOrderNotificationAsync(customer.PhoneNumber, customer.FullName, orderNumber, totalAmount, itemsDescription);
            }
            #pragma warning restore CS4014 // Because this call is not awaited, execution of the current method continues before the call is completed

            return await GetOrderByIdAsync(order.OrderId) ?? throw new InvalidOperationException("Failed to retrieve created order");
        }

        public async Task<PaginatedResponse<OrderSummaryDto>> GetOrdersAsync(int page = 1, int pageSize = 20, string? status = null, DateTime? fromDate = null, DateTime? toDate = null, string? search = null)
        {
            var query = _context.Orders
                .Include(o => o.Customer)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && Enum.TryParse<OrderStatus>(status, true, out var orderStatus))
                query = query.Where(o => o.Status == orderStatus);

            if (fromDate.HasValue)
                query = query.Where(o => o.OrderedAt >= fromDate);

            if (toDate.HasValue)
                query = query.Where(o => o.OrderedAt <= toDate);

            if (!string.IsNullOrEmpty(search))
                query = query.Where(o => o.OrderNumber.Contains(search) || 
                                       o.Customer!.FullName.ToLower().Contains(search.ToLower()) ||
                                       o.Customer.PhoneNumber.Contains(search));

            var totalCount = await query.CountAsync();
            var orders = await query
                .OrderByDescending(o => o.OrderedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(o => o.OrderItems)
                .ToListAsync();

            var dtos = orders.Select(o => new OrderSummaryDto
            {
                OrderId = o.OrderId,
                OrderNumber = o.OrderNumber,
                CustomerName = o.Customer!.FullName,
                PhoneNumber = o.Customer.PhoneNumber,
                Email = o.Customer.Email,
                TotalAmount = o.TotalAmount,
                PaymentMethod = o.PaymentMethod.ToString(),
                PaymentStatus = o.PaymentStatus.ToString(),
                Status = o.Status.ToString(),
                StatusDisplay = GetStatusDisplay(o.Status),
                ItemCount = o.OrderItems.Count,
                OrderedAt = o.OrderedAt,
                DeliveredAt = o.DeliveredAt,
                TrackingNumber = o.TrackingNumber,
                Courier = o.Courier
            }).ToList();

            return new PaginatedResponse<OrderSummaryDto>
            {
                Items = dtos,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
            };
        }

        public async Task<object> GetOrderSummaryAsync()
        {
            var today = DateTime.UtcNow.Date;
            var totalOrders = await _context.Orders.CountAsync();
            var newCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.New);
            var inProgressCount = await _context.Orders.CountAsync(o => o.Status != OrderStatus.Delivered && o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Returned);
            var deliveredTodayCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Delivered && o.DeliveredAt != null && o.DeliveredAt.Value.Date == today);
            var cancelledCount = await _context.Orders.CountAsync(o => o.Status == OrderStatus.Cancelled);

            return new
            {
                totalOrders,
                newCount,
                inProgressCount,
                deliveredTodayCount,
                cancelledCount
            };
        }

        public async Task<OrderDto?> GetOrderByIdAsync(int id)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .Include(o => o.StatusLogs)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null) return null;

            return new OrderDto
            {
                OrderId = order.OrderId,
                OrderNumber = order.OrderNumber,
                TotalAmount = order.TotalAmount,
                Status = order.Status.ToString(),
                StatusDisplay = GetStatusDisplay(order.Status),
                OrderedAt = order.OrderedAt,
                DeliveredAt = order.DeliveredAt,
                DeliveryProofNote = order.DeliveryProofNote,
                TrackingNumber = order.TrackingNumber,
                Courier = order.Courier,
                CancelReason = order.CancelReason,
                PaymentMethod = order.PaymentMethod.ToString(),
                PaymentStatus = order.PaymentStatus.ToString(),
                RazorpayPaymentId = order.RazorpayPaymentId,
                Customer = new CustomerOrderDto
                {
                    CustomerId = order.Customer!.CustomerId,
                    FullName = order.Customer.FullName,
                    PhoneNumber = order.Customer.PhoneNumber,
                    Email = order.Customer.Email,
                    AddressLine1 = order.Customer.AddressLine1,
                    AddressLine2 = order.Customer.AddressLine2,
                    City = order.Customer.City,
                    State = order.Customer.State,
                    Pincode = order.Customer.Pincode
                },
                Items = order.OrderItems.Select(oi => new OrderItemDto
                {
                    OrderItemId = oi.OrderItemId,
                    ProductId = oi.ProductId,
                    ProductName = oi.ProductNameSnapshot,
                    UnitPrice = oi.UnitPrice,
                    Quantity = oi.Quantity,
                    LineTotal = oi.LineTotal
                }).ToList(),
                StatusLogs = order.StatusLogs.OrderByDescending(sl => sl.ChangedAt).Select(sl => new OrderStatusLogDto
                {
                    LogId = sl.LogId,
                    FromStatus = sl.FromStatus?.ToString(),
                    ToStatus = sl.ToStatus.ToString(),
                    ChangedBy = sl.ChangedBy,
                    ChangedAt = sl.ChangedAt,
                    Notes = sl.Notes
                }).ToList()
            };
        }

        public async Task<OrderDto> UpdateOrderStatusAsync(int id, UpdateOrderStatusRequest request, int? adminUserId, string? adminName)
        {
            var order = await _context.Orders
                .Include(o => o.Customer)
                .Include(o => o.OrderItems)
                .Include(o => o.StatusLogs)
                .FirstOrDefaultAsync(o => o.OrderId == id);

            if (order == null)
                throw new InvalidOperationException("Order not found");

            if (!Enum.TryParse<OrderStatus>(request.NewStatus, true, out var newStatus))
                throw new InvalidOperationException("Invalid order status");

            if (!IsValidStatusTransition(order.Status, newStatus))
                throw new InvalidOperationException($"Cannot transition from {order.Status} to {newStatus}");

            if (newStatus == OrderStatus.Cancelled && string.IsNullOrWhiteSpace(request.CancelReason))
                throw new InvalidOperationException("Cancel reason is required");

            if (newStatus == OrderStatus.Delivered)
            {
                order.DeliveredAt = DateTime.UtcNow;
                order.DeliveredByUserId = adminUserId;
                order.DeliveryProofNote = request.DeliveryProofNote;
            }
            else
            {
                order.DeliveredAt = null;
                order.DeliveredByUserId = null;
            }

            if (!string.IsNullOrWhiteSpace(request.TrackingNumber))
                order.TrackingNumber = request.TrackingNumber;

            if (!string.IsNullOrWhiteSpace(request.Courier))
                order.Courier = request.Courier;

            if (newStatus == OrderStatus.Cancelled)
                order.CancelReason = request.CancelReason;
            else if (newStatus != OrderStatus.Cancelled)
                order.CancelReason = null;

            var oldStatus = order.Status;
            order.Status = newStatus;
            order.UpdatedAt = DateTime.UtcNow;

            _context.Orders.Update(order);

            // Log status change
            var statusLog = new OrderStatusLog
            {
                OrderId = order.OrderId,
                FromStatus = oldStatus,
                ToStatus = newStatus,
                ChangedBy = string.IsNullOrWhiteSpace(adminName) ? "Admin" : adminName,
                Notes = request.Notes
            };

            _context.OrderStatusLogs.Add(statusLog);
            await _context.SaveChangesAsync();

            _logger.LogInformation($"Order status updated: {order.OrderNumber} from {oldStatus} to {newStatus}");

            return await GetOrderByIdAsync(id) ?? throw new InvalidOperationException("Failed to retrieve updated order");
        }

        private bool IsValidStatusTransition(OrderStatus from, OrderStatus to)
        {
            return (from, to) switch
            {
                (OrderStatus.New, OrderStatus.Confirmed) => true,
                (OrderStatus.New, OrderStatus.Cancelled) => true,
                (OrderStatus.Confirmed, OrderStatus.Processing) => true,
                (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
                (OrderStatus.Processing, OrderStatus.Shipped) => true,
                (OrderStatus.Processing, OrderStatus.Cancelled) => true,
                (OrderStatus.Shipped, OrderStatus.OutForDelivery) => true,
                (OrderStatus.Shipped, OrderStatus.Cancelled) => true,
                (OrderStatus.OutForDelivery, OrderStatus.Delivered) => true,
                (OrderStatus.OutForDelivery, OrderStatus.Cancelled) => true,
                (OrderStatus.Delivered, OrderStatus.Returned) => true,
                _ => false
            };
        }

        private static string GetStatusDisplay(OrderStatus status) => status switch
        {
            OrderStatus.New => "New",
            OrderStatus.Confirmed => "Confirmed",
            OrderStatus.Processing => "Processing",
            OrderStatus.Shipped => "Shipped",
            OrderStatus.OutForDelivery => "Out for Delivery",
            OrderStatus.Delivered => "Delivered",
            OrderStatus.Cancelled => "Cancelled",
            OrderStatus.Returned => "Returned",
            _ => status.ToString()
        };
    }
}
