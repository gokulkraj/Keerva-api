namespace KeervaBotonics.API.Services.Interfaces
{
    public interface IWhatsAppService
    {
        Task SendOrderNotificationAsync(string phoneNumber, string customerName, string orderNumber, decimal totalAmount, List<string> items);
    }
}
