using ASC.Model;

namespace ASC.Web.Areas.ServiceRequests.Models
{
    public class DashboardViewModel
    {
        public List<ServiceRequest> ServiceRequests { get; set; }
            = new List<ServiceRequest>();

        public int TotalRequests { get; set; }

        public int NewRequests { get; set; }

        public int InProgressRequests { get; set; }

        public int CompletedRequests { get; set; }

        public string CurrentRole { get; set; } = string.Empty;

        public string CurrentUserEmail { get; set; } = string.Empty;

        public bool CanManageAccounts { get; set; }

        public List<string> AvailableRoles { get; set; }
            = new List<string>();

        public List<AccountAccessViewModel> Accounts { get; set; }
            = new List<AccountAccessViewModel>();
    }

    public class AccountAccessViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public List<string> Roles { get; set; } = new List<string>();
    }

    public class AccountAccessUpdateViewModel
    {
        public string UserId { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public List<string> SelectedRoles { get; set; } = new List<string>();
    }
}
