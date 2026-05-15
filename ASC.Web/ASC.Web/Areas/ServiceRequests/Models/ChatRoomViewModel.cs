namespace ASC.Web.Areas.ServiceRequests.Models
{
    public class ChatRoomViewModel
    {
        public string ServiceRequestId { get; set; } = string.Empty;

        public string CustomerEmail { get; set; } = string.Empty;

        public string VehicleName { get; set; } = string.Empty;

        public string VehicleType { get; set; } = string.Empty;

        public string RequestedServices { get; set; } = string.Empty;

        public string? ServiceEngineer { get; set; }

        public string Status { get; set; } = string.Empty;

        public string CurrentUserEmail { get; set; } = string.Empty;
    }
}
