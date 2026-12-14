using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TaskFlow.Application.Common.Interfaces;
using TaskFlow.Infrastructure.Hubs;

namespace TaskFlow.Infrastructure.Services;

public class SignalRNotificationService(
    IHubContext<BoardHub> hub,
    IApplicationDbContext context,
    ILogger<SignalRNotificationService> logger
) : ISignalRNotificationService
{
    public Task NotifyBoardChangedAsync(int boardId) =>
        SendAsync(boardId, "BoardChanged", new { boardId });

    public Task NotifyCardMovedAsync(int boardId, int cardId, int newColumnId, int newOrder) =>
        SendAsync(boardId, "CardMoved", new { cardId, newColumnId, newOrder });

    public Task NotifyCommentAddedAsync(int boardId, int cardId) =>
        SendAsync(boardId, "CommentAdded", new { cardId });

    public Task NotifyAccessRevokedAsync(int boardId, int membershipId) =>
        SendAsync(boardId, "BoardAccessRevoked", new { boardId }, [membershipId]);

    public Task NotifyBoardDeletedAsync(int boardId, IReadOnlyList<int> membershipIds) =>
        SendAsync(boardId, "BoardDeleted", new { boardId }, membershipIds);

    private async Task SendAsync(int boardId, string eventName, object payload,
        IReadOnlyList<int>? formerMembershipIds = null)
    {
        try
        {
            // A new invitation creates a new membership and requires a fresh subscription.
            var membershipIds = formerMembershipIds ?? await context.BoardMembers
                .Where(member => member.BoardId == boardId)
                .Select(member => member.Id)
                .ToListAsync();

            if (membershipIds.Count == 0) return;

            var groups = membershipIds.Select(BoardHub.MemberGroup).ToArray();
            await hub.Clients.Groups(groups).SendAsync(eventName, payload);
        }
        catch (Exception error)
        {
            logger.LogWarning(error, "Could not send {EventName} for board {BoardId}", eventName, boardId);
        }
    }
}
