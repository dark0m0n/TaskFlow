using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Interfaces;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Boards.Commands.DeleteBoardMember;

public class DeleteBoardMemberHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUserService,
    IBoardAuthorizationService authorizationService,
    ISignalRNotificationService notifications
) : IRequestHandler<DeleteBoardMemberCommand, bool>
{
    private readonly IApplicationDbContext _context = context;
    private readonly ICurrentUserService _currentUserService = currentUserService;
    private readonly IBoardAuthorizationService _authorizationService = authorizationService;

    public async Task<bool> Handle(DeleteBoardMemberCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = _currentUserService.UserId 
            ?? throw new UnauthorizedAccessException("User is not authenticated");

        var isSelfRemoval = currentUserId == request.MemberId;
        var requiredRole = isSelfRemoval ? BoardRole.Viewer : BoardRole.Admin;
        if (!await _authorizationService.HasAccessAsync(request.BoardId, currentUserId, requiredRole))
            throw new UnauthorizedAccessException("Only an admin can remove another member");

        var board = await _context.Boards
            .FirstOrDefaultAsync(b => b.Id == request.BoardId, cancellationToken)
            ?? throw new KeyNotFoundException("Board does not exist");

        if (board.OwnerId == request.MemberId)
            throw new InvalidOperationException("Cannot remove the owner of the board");

        var targetMember = await _context.BoardMembers
            .FirstOrDefaultAsync(m => m.BoardId == request.BoardId && m.UserId == request.MemberId, cancellationToken)
            ?? throw new InvalidOperationException("This user is not board member");

        _context.BoardMembers.Remove(targetMember);
        await _context.SaveChangesAsync(cancellationToken);
        await notifications.NotifyAccessRevokedAsync(request.BoardId, targetMember.Id);
        await notifications.NotifyBoardChangedAsync(request.BoardId);

        return true;
    }
}
