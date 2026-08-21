namespace KeervaBotonics.API.DTOs.Requests
{
    public class LoginRequest
    {
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }

    public class CreateCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpdateCategoryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class CreateProductRequest
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public string FullDescription { get; set; } = string.Empty;
        public string? KeyBenefits { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; } = true;
        public IFormFile? PrimaryImage { get; set; }
        public List<IFormFile>? AdditionalImages { get; set; }
    }

    public class UpdateProductRequest
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string ShortDescription { get; set; } = string.Empty;
        public string FullDescription { get; set; } = string.Empty;
        public string? KeyBenefits { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public bool IsFeatured { get; set; }
        public bool IsActive { get; set; } = true;
        public IFormFile? PrimaryImage { get; set; }
        public List<IFormFile>? AdditionalImages { get; set; }
    }

    public class PlaceOrderRequest
    {
        public CustomerDetailsRequest Customer { get; set; } = new();
        public List<OrderItemRequest> Items { get; set; } = new();
        public string PaymentMethod { get; set; } = "COD";
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }
        public string? RazorpaySignature { get; set; }
    }

    public class CreateRazorpayOrderRequest
    {
        public CustomerDetailsRequest Customer { get; set; } = new();
        public List<OrderItemRequest> Items { get; set; } = new();
    }

    public class CustomerDetailsRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string PhoneNumber { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string AddressLine1 { get; set; } = string.Empty;
        public string? AddressLine2 { get; set; }
        public string City { get; set; } = string.Empty;
        public string State { get; set; } = string.Empty;
        public string Pincode { get; set; } = string.Empty;
    }

    public class OrderItemRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    public class UpdateOrderStatusRequest
    {
        public string NewStatus { get; set; } = string.Empty;
        public string? Notes { get; set; }
        public string? DeliveryProofNote { get; set; }
        public string? TrackingNumber { get; set; }
        public string? Courier { get; set; }
        public string? CancelReason { get; set; }
    }

    public class ContactInquiryRequest
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Phone { get; set; }
        public string? Subject { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
