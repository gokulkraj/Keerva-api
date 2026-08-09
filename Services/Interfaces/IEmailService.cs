namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IEmailService
    {
        Task SendOrderConfirmationAsync(string customerEmail, string customerName, string orderNumber, decimal totalAmount, List<string> items);
    }
}
