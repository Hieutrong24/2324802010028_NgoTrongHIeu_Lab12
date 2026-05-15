using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace ASC.Web.Hubs
{
    [Authorize]
    public class PromotionHub : Hub
    {
    }
}
