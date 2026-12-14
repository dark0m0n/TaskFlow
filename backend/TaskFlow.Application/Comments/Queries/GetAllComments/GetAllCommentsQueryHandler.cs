using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Comments.DTOs;
using TaskFlow.Application.Common.Interfaces;

namespace TaskFlow.Application.Comments.Queries.GetAllComments;

public class GetAllCommentsQueryHandler(IApplicationDbContext context, ICurrentUserService currentUser)
    : IRequestHandler<GetAllCommentsQuery, List<CommentDto>?>
{
    public async Task<List<CommentDto>?> Handle(GetAllCommentsQuery request, CancellationToken cancellationToken)
    {
        var userId = currentUser.UserId;
        if (userId is null) return null;

        return await context.Cards
            .AsNoTracking()
            .Where(card => card.Id == request.CardId && card.Column.Board.Members.Any(member => member.UserId == userId))
            .Select(card => card.Comments
                .OrderBy(comment => comment.CreatedAt)
                .ThenBy(comment => comment.Id)
                .Select(comment => new CommentDto
                {
                    Id = comment.Id,
                    Content = comment.Content,
                    CreatedAt = comment.CreatedAt,
                    UserId = comment.UserId,
                    CardId = comment.CardId
                })
                .ToList())
            .FirstOrDefaultAsync(cancellationToken);
    }
}
