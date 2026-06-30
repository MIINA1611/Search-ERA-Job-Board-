using Microsoft.AspNetCore.SignalR;

namespace Job_Board_Graduation_Project.Hubs
{
    public class SendCommentHub : Hub
    {
        public async Task JoinCompanyPage(string companyId)
        {
            // بنحط اليوزر في "أوضة" باسم الشركة
            await Groups.AddToGroupAsync(Context.ConnectionId, companyId);
        }
    }

}
