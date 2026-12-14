using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Interfaces;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Data;

public class TaskFlowDbContext(DbContextOptions<TaskFlowDbContext> options)
    : IdentityDbContext<AppUser>(options), IApplicationDbContext
{
    public DbSet<Board> Boards => Set<Board>();
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<Column> Columns => Set<Column>();
    public DbSet<Card> Cards => Set<Card>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    public Task<int> UpdateManagedBoardAsync(int boardId, string userId, string title, string description,
        CancellationToken cancellationToken) =>
        ManagedBoard(boardId, userId).ExecuteUpdateAsync(
            updates => updates.SetProperty(board => board.Title, title)
                .SetProperty(board => board.Description, description),
            cancellationToken);

    public Task<int> DeleteManagedBoardAsync(int boardId, string userId, CancellationToken cancellationToken) =>
        ManagedBoard(boardId, userId).ExecuteDeleteAsync(cancellationToken);

    private IQueryable<Board> ManagedBoard(int boardId, string userId) =>
        Boards.Where(board => board.Id == boardId &&
            (board.OwnerId == userId || board.Members.Any(member => member.UserId == userId && member.Role == BoardRole.Admin)));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TaskFlowDbContext).Assembly);
    }
}
