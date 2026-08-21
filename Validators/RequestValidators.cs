using FluentValidation;
using KeervaBotonics.API.DTOs.Requests;

namespace KeervaBotonics.API.Validators
{
    public class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Email must be a valid email address");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Password is required")
                .MinimumLength(8).WithMessage("Password must be at least 8 characters");
        }
    }

    public class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
    {
        public CreateCategoryRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Category name is required")
                .Length(2, 100).WithMessage("Category name must be between 2 and 100 characters");

            RuleFor(x => x.Slug)
                .NotEmpty().WithMessage("Slug is required")
                .Length(2, 120).WithMessage("Slug must be between 2 and 120 characters")
                .Matches(@"^[a-z0-9\-]+$").WithMessage("Slug can only contain lowercase letters, numbers, and hyphens");

            RuleFor(x => x.Description)
                .MaximumLength(500).WithMessage("Description cannot exceed 500 characters");
        }
    }

    public class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
    {
        public CreateProductRequestValidator()
        {
            RuleFor(x => x.CategoryId)
                .GreaterThan(0).WithMessage("Category is required");

            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Product name is required")
                .Length(2, 200).WithMessage("Product name must be between 2 and 200 characters");

            RuleFor(x => x.Price)
                .GreaterThan(0).WithMessage("Price must be greater than 0");

            RuleFor(x => x.ShortDescription)
                .NotEmpty().WithMessage("Short description is required")
                .Length(10, 500).WithMessage("Short description must be between 10 and 500 characters");

            RuleFor(x => x.FullDescription)
                .NotEmpty().WithMessage("Full description is required")
                .Length(10, 5000).WithMessage("Full description must be between 10 and 5000 characters");

            RuleFor(x => x.PrimaryImage)
                .NotNull().WithMessage("Primary image is required")
                .Must(f => f != null && (f.ContentType is "image/jpeg" or "image/png" or "image/webp"))
                .WithMessage("Primary image must be JPEG, PNG, or WEBP")
                .Must(f => f != null && f.Length <= 5 * 1024 * 1024)
                .WithMessage("Primary image must not exceed 5MB");

            RuleForEach(x => x.AdditionalImages)
                .Must(f => f != null && (f.ContentType is "image/jpeg" or "image/png" or "image/webp"))
                .WithMessage("Additional images must be JPEG, PNG, or WEBP")
                .Must(f => f != null && f.Length <= 5 * 1024 * 1024)
                .WithMessage("Additional images must not exceed 5MB");
        }
    }

    public class PlaceOrderRequestValidator : AbstractValidator<PlaceOrderRequest>
    {
        public PlaceOrderRequestValidator()
        {
            RuleFor(x => x.Customer)
                .NotNull().WithMessage("Customer details are required")
                .SetValidator(new CustomerDetailsRequestValidator());

            RuleFor(x => x.Items)
                .NotNull().WithMessage("Order items are required")
                .Must(x => x.Count > 0).WithMessage("At least one item is required");

            RuleForEach(x => x.Items)
                .SetValidator(new OrderItemRequestValidator());

            RuleFor(x => x.PaymentMethod)
                .Must(x => x is "COD" or "Razorpay").WithMessage("Payment method must be COD or Razorpay");

            RuleFor(x => x.RazorpayOrderId)
                .NotEmpty().WithMessage("Razorpay order ID is required for online payment")
                .When(x => x.PaymentMethod == "Razorpay");

            RuleFor(x => x.RazorpayPaymentId)
                .NotEmpty().WithMessage("Razorpay payment ID is required for online payment")
                .When(x => x.PaymentMethod == "Razorpay");

            RuleFor(x => x.RazorpaySignature)
                .NotEmpty().WithMessage("Razorpay signature is required for online payment")
                .When(x => x.PaymentMethod == "Razorpay");
        }
    }

    public class CreateRazorpayOrderRequestValidator : AbstractValidator<CreateRazorpayOrderRequest>
    {
        public CreateRazorpayOrderRequestValidator()
        {
            RuleFor(x => x.Customer)
                .NotNull().WithMessage("Customer details are required")
                .SetValidator(new CustomerDetailsRequestValidator());

            RuleFor(x => x.Items)
                .NotNull().WithMessage("Order items are required")
                .Must(x => x.Count > 0).WithMessage("At least one item is required");

            RuleForEach(x => x.Items)
                .SetValidator(new OrderItemRequestValidator());
        }
    }

    public class CustomerDetailsRequestValidator : AbstractValidator<CustomerDetailsRequest>
    {
        public CustomerDetailsRequestValidator()
        {
            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Full name is required")
                .Length(2, 100).WithMessage("Full name must be between 2 and 100 characters")
                .Matches(@"^[a-zA-Z\s]+$").WithMessage("Full name can only contain letters and spaces");

            RuleFor(x => x.PhoneNumber)
                .NotEmpty().WithMessage("Phone number is required")
                .Matches(@"^[6-9]\d{9}$").WithMessage("Phone number must be a valid 10-digit Indian mobile number");

            RuleFor(x => x.Email)
                .EmailAddress().WithMessage("Email must be a valid email address")
                .When(x => !string.IsNullOrEmpty(x?.Email));

            RuleFor(x => x.AddressLine1)
                .NotEmpty().WithMessage("Address line 1 is required")
                .Length(5, 200).WithMessage("Address line 1 must be between 5 and 200 characters");

            RuleFor(x => x.AddressLine2)
                .MaximumLength(200).WithMessage("Address line 2 cannot exceed 200 characters");

            RuleFor(x => x.City)
                .NotEmpty().WithMessage("City is required")
                .Length(2, 100).WithMessage("City must be between 2 and 100 characters")
                .Matches(@"^[a-zA-Z\s]+$").WithMessage("City can only contain letters and spaces");

            RuleFor(x => x.State)
                .NotEmpty().WithMessage("State is required")
                .Length(2, 100).WithMessage("State must be between 2 and 100 characters");

            RuleFor(x => x.Pincode)
                .NotEmpty().WithMessage("Pincode is required")
                .Matches(@"^\d{6}$").WithMessage("Pincode must be exactly 6 digits");
        }
    }

    public class OrderItemRequestValidator : AbstractValidator<OrderItemRequest>
    {
        public OrderItemRequestValidator()
        {
            RuleFor(x => x.ProductId)
                .GreaterThan(0).WithMessage("Product ID is required");

            RuleFor(x => x.Quantity)
                .GreaterThan(0).WithMessage("Quantity must be greater than 0")
                .LessThanOrEqualTo(100).WithMessage("Quantity cannot exceed 100");
        }
    }

    public class ContactInquiryRequestValidator : AbstractValidator<ContactInquiryRequest>
    {
        public ContactInquiryRequestValidator()
        {
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Name is required")
                .Length(2, 100).WithMessage("Name must be between 2 and 100 characters");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Email is required")
                .EmailAddress().WithMessage("Email must be a valid email address");

            RuleFor(x => x.Phone)
                .Matches(@"^\d{10}$").WithMessage("Phone must be 10 digits")
                .When(x => !string.IsNullOrEmpty(x?.Phone));

            RuleFor(x => x.Subject)
                .MaximumLength(200).WithMessage("Subject cannot exceed 200 characters");

            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("Message is required")
                .Length(10, 2000).WithMessage("Message must be between 10 and 2000 characters");
        }
    }
}
