using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Activities.DTOs;
using TaskFlow.Application.Common.Interfaces;

namespace TaskFlow.Application.Activities.Queries.GetBoardActivity;

public class GetBoardActivityQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<GetBoardActivityQuery, List<ActivityLogDto>?>
{
    public async Task<List<ActivityLogDto>?> Handle(GetBoardActivityQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return null;

        var limit = request.Limit <= 0 ? 20 : Math.Min(request.Limit, 100);
        return await context.Boards
            .AsNoTracking()
            .Where(board => board.Id == request.BoardId && board.Members.Any(member => member.UserId == userId))
            .Select(board => board.ActivityLogs
                .OrderByDescending(log => log.CreatedAt)
                .ThenByDescending(log => log.Id)
                .Take(limit)
                .Select(log => new ActivityLogDto
                {
                    Id = log.Id,
                    BoardId = log.BoardId,
                    UserId = log.UserId,
                    Action = log.Action,
                    Details = log.Details,
                    CreatedAt = log.CreatedAt
                })
                .ToList())
            .FirstOrDefaultAsync(cancellationToken);
    }
}
