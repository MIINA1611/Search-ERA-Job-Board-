using System.Security.Claims;
using Job_Board_Graduation_Project.Hubs;
using JobBoard.Domain.Model;
using JobBoard.Infrastructure.DTO.NotificationDTOS;
using JobBoard.Infrastructure.Repository;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace Job_Board_Graduation_Project.Controllers.UserServices
{
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {

        private readonly IUnitOfWork _unitOfWork;
        private readonly IHubContext<NotificationHub> _hubContext;

        public NotificationController(IUnitOfWork unitOfWork, IHubContext<NotificationHub> hubContext)
        {
            _hubContext = hubContext;
            _unitOfWork = unitOfWork;
        }
        [HttpPost("SendNotification/{Id}")]//User Id
        [Authorize(Roles = Helper.AdminRole)]
        public async Task<IActionResult> SendNotificationToSpecificUser([FromBody] NotificationDTO notificationDTO, string Id)
        {
            if(ModelState.IsValid == false)
            {
                return BadRequest(ModelState);
            }

            var NotificationData = new Notification()
            {
                Message = notificationDTO.Message,
                Type = notificationDTO.Type,
                UserId = Id,
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.UtcNow,
                IsRead = false
            };
            await _unitOfWork.Notification.AddAsync(NotificationData);
            await _unitOfWork.CompleteAsync();
            await _hubContext.Clients.User(Id).SendAsync("ReceiveNotification", notificationDTO.Message);
            return Ok("Notification sent successfully");
        }
        [HttpGet("GetUserNotifications")]
        [Authorize(Roles =  Helper.JobSeekerRole + "," + Helper.EmployerRole + "," + Helper.AdminRole)]
        public async Task<IActionResult> GetUserNotifications()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var notifications = await _unitOfWork.Notification.GetAll(n => n.UserId == userId);

            if(notifications == null || !notifications.Any())
            {
                return NotFound("No notifications found for the user.");
            }

            var NotificationsDTO = notifications.Select(n => new GetNotificationsDTO
            {
                UserId = n.UserId,
                Message = n.Message,
                Type = n.Type,
                Id = n.Id,
                CreatedAt = n.CreatedAt,
                IsRead = n.IsRead
            }).ToList();
            return Ok(NotificationsDTO);
        }
        [HttpGet("GetDetailForNotification/{Id:guid}")]
        [Authorize(Roles = Helper.JobSeekerRole + "," + Helper.EmployerRole + "," + Helper.AdminRole)]
        public async Task<IActionResult> GetDetailForNotification(Guid Id)
        {
            var UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var notification = await _unitOfWork.Notification.GetBy(n => n.Id == Id && n.UserId == UserId);
            if (notification == null)
            {
                return NotFound("Notification not found.");
            }
            notification.IsRead = true;
            _unitOfWork.Notification.Update(notification);
            await _unitOfWork.CompleteAsync();

            var NotificationDetailDTO = new GetDetailsOfNotificationDTO
            {
                UserId = notification.UserId,
                Message = notification.Message,
                Type = notification.Type,
                Id = notification.Id,
                CreatedAt = notification.CreatedAt,
            };
            return Ok(NotificationDetailDTO);
        }
    }
}
