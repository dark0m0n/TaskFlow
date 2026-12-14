using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Interfaces;

namespace TaskFlow.Infrastructure.Hubs;

[Authorize]
public class BoardHub(IApplicationDbContext context) : Hub
{
    public async Task JoinBoard(int boardId)
    {
        var group = await GetGroupAsync(boardId);
        if (group is null) throw new HubException("Board is unavailable.");

        await Groups.AddToGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
    }

    public async Task LeaveBoard(int boardId)
    {
        var group = await GetGroupAsync(boardId);
        if (group is not null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, group, Context.ConnectionAborted);
    }

    internal static string MemberGroup(int membershipId) => $"board_member_{membershipId}";

    private async Task<string?> GetGroupAsync(int boardId)
    {
        var userId = Context.UserIdentifier;
        if (userId is null) return null;

        var id = await context.BoardMembers
            .Where(member => member.BoardId == boardId && member.UserId == userId)
            .Select(member => (int?)member.Id)
            .FirstOrDefaultAsync(Context.ConnectionAborted);

        return id.HasValue ? MemberGroup(id.Value) : null;
    }
}
