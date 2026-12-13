namespace TingkinWash.ViewModels
{
    public class AdminDashboardViewModel
    {
        public int TotalCustomers { get; set; }

        public int TotalBookings { get; set; }

        public int PendingBookings { get; set; }

        public int CompletedBookings { get; set; }

        public int ProcessingBookings { get; set; }

        public int CancelledBookings { get; set; }

        public decimal TotalSales { get; set; }

        public List<RecentBookingViewModel> RecentBookings
        { get; set; } = new();

        public List<string> SalesLabels
        { get; set; } = new();

        public List<decimal> SalesValues
        { get; set; } = new();
    }

    public class RecentBookingViewModel
    {
        public int BookingId { get; set; }

        public string CustomerName { get; set; } = "";

        public string ServiceName { get; set; } = "";

        public DateTime BookingDate { get; set; }

        public decimal? Amount { get; set; }

        public string Status { get; set; } = "";
    }
}