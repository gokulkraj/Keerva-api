namespace KeervaBotonics.API.Helpers
{
    public static class OrderNumberGenerator
    {
        public static string GenerateOrderNumber(int sequenceNumber)
        {
            // Format: KB-YYYY#### where YYYY is year and #### is zero-padded sequence
            int year = DateTime.UtcNow.Year;
            string orderNumber = $"KB-{year}{sequenceNumber:D4}";
            return orderNumber;
        }
    }
}
