using MediatR;
using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Common.Interfaces;
using TaskFlow.Application.Users.DTOs;

namespace TaskFlow.Application.Users.Queries.SearchUserByEmail;

public class SearchUserByEmailQueryHandler(IApplicationDbContext context)
    : IRequestHandler<SearchUserByEmailQuery, List<UserDto>>
{
    private readonly IApplicationDbContext _context = context;

    public async Task<List<UserDto>> Handle(SearchUserByEmailQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.EmailQuery))
            return [];

        var query = request.EmailQuery.Trim().ToUpperInvariant();

        return await _context.Users
            .AsNoTracking()
            .Where(u => u.Email != null && (u.NormalizedEmail ?? u.Email.ToUpper()).Contains(query))
            .OrderByDescending(u => (u.NormalizedEmail ?? u.Email!.ToUpper()) == query)
            .ThenBy(u => u.Email)
            .ThenBy(u => u.Id)
            .Take(10)
            .Select(u => new UserDto
            {
                Id = u.Id,
                Email = u.Email!,
                UserName = u.UserName ?? u.Email!
            })
            .ToListAsync();
    }
}
