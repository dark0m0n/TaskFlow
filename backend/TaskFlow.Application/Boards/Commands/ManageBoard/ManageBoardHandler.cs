using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Interfaces;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Boards.Commands.ManageBoard;

public enum BoardMutationResult
{
    Success,
    Forbidden,
    NotFound,
    Unauthenticated
}

public record UpdateBoardCommand(int BoardId, string Title, string Description) : IRequest<BoardMutationResult>;

public record DeleteBoardCommand(int BoardId) : IRequest<BoardMutationResult>;

public class ManageBoardHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser,
    ISignalRNotificationService notifications
)
    : IRequestHandler<UpdateBoardCommand, BoardMutationResult>, IRequestHandler<DeleteBoardCommand, BoardMutationResult>
{
    public async Task<BoardMutationResult> Handle(UpdateBoardCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return BoardMutationResult.Unauthenticated;

        var updated = await context.UpdateManagedBoardAsync(
            request.BoardId, userId, request.Title, request.Description, cancellationToken);
        if (updated > 0) await notifications.NotifyBoardChangedAsync(request.BoardId);
        return await GetResultAsync(updated, request.BoardId, userId, cancellationToken);
    }

    public async Task<BoardMutationResult> Handle(DeleteBoardCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return BoardMutationResult.Unauthenticated;

        var membershipIds = await context.Boards
            .Where(board => board.Id == request.BoardId && (board.OwnerId == userId ||
                board.Members.Any(member => member.UserId == userId && member.Role == BoardRole.Admin)))
            .SelectMany(board => board.Members)
            .Select(member => member.Id)
            .ToListAsync(cancellationToken);

        var deleted = await context.DeleteManagedBoardAsync(request.BoardId, userId, cancellationToken);
        if (deleted > 0) await notifications.NotifyBoardDeletedAsync(request.BoardId, membershipIds);
        return await GetResultAsync(deleted, request.BoardId, userId, cancellationToken);
    }

    private async Task<BoardMutationResult> GetResultAsync(int affected, int boardId, string userId,
        CancellationToken cancellationToken)
    {
        if (affected > 0) return BoardMutationResult.Success;

        var isMember = await context.BoardMembers.AnyAsync(
            member => member.BoardId == boardId && member.UserId == userId, cancellationToken);
        return isMember ? BoardMutationResult.Forbidden : BoardMutationResult.NotFound;
    }
}
