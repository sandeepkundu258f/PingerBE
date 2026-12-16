using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Pinger.Application.DTOs;
using Pinger.Application.DTOs.DeviceHubDTOs;
using Pinger.Application.Services.Interface;
using Pinger.Infrastructure.Services;

namespace Pinger.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DeviceHubController(
    IDeviceHubService deviceHubService,
    SignalRSessionManager sessionManager,
    IHubContext<Hubs.DeviceHub> hubContext) : ControllerBase
{
    [ProducesResponseType(typeof(IEnumerable<DeviceListResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(StandardResponseDto), StatusCodes.Status401Unauthorized)]
    [HttpGet("DeviceList")]
    public async Task<IActionResult> GetDeviceList()
    {
        try
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!string.IsNullOrEmpty(userIdString))
            {
                var userId = int.Parse(userIdString);
                var deviceList = await deviceHubService.ListDevices(userId);
                return Ok(deviceList);
            }
            return StatusCode(StatusCodes.Status401Unauthorized, new StandardResponseDto("Invalid user"));
            
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }

    [ProducesResponseType(typeof(StandardResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(StandardResponseDto), StatusCodes.Status404NotFound)]
    [HttpDelete("{sessionId}/TerminateSession")]
    public async Task<IActionResult> TerminateSession([FromRoute] string sessionId)
    {
        try
        {
            // Abort the live hub connection if one exists (also removes the DB row).
            var kicked = await sessionManager.KickSession(sessionId);

            // Always remove the session row so offline/orphaned entries can be cleaned up too.
            var removed = await deviceHubService.RemoveSession(sessionId);

            if (kicked || removed)
            {
                // Notify the user's other logged-in sessions so they refresh their device list.
                var targetUserId = await sessionManager.ResolveUserIdForSession(sessionId, HttpContext.RequestServices);
                if (targetUserId.HasValue)
                {
                    await hubContext.Clients.User(targetUserId.Value.ToString()).SendAsync("UpdateDeviceList");
                }

                return Ok(new StandardResponseDto($"Session {sessionId} terminated."));
            }

            return NotFound(new StandardResponseDto("Session not found."));
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            throw;
        }
    }
}