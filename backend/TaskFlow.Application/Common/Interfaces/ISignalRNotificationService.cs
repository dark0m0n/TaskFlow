namespace TaskFlow.Application.Common.Interfaces;

public interface ISignalRNotificationService
{
    Task NotifyBoardChangedAsync(int boardId);
    Task NotifyCardMovedAsync(int boardId, int cardId, int newColumnId, int newOrder);
    Task NotifyCommentAddedAsync(int boardId, int cardId);
    Task NotifyAccessRevokedAsync(int boardId, int membershipId);
    Task NotifyBoardDeletedAsync(int boardId, IReadOnlyList<int> membershipIds);
}
