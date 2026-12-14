using Core.FilterParamsModels;
using Core.Models.Rooms;
using Core.SharedModels.Response;
using Infrastructure.Persistence.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Persistence.Queries;

public sealed class RoomQueries(ApplicationDbContext context)
{
    public async Task<PaginatedResult<RoomDto>> GetPageAsync(PagingParams paging, CancellationToken cancellationToken)
    {
        var rooms = context.Rooms.AsNoTracking();
        var offset = checked((paging.PageNumber - 1) * paging.PageSize);
        var totalItems = await rooms.LongCountAsync(cancellationToken);
        var totalPages = (totalItems + paging.PageSize - 1) / paging.PageSize;

        var items = await rooms
            .OrderBy(room => room.Id)
            .Skip(offset)
            .Take(paging.PageSize)
            .Select(room => new RoomDto(room.Id, room.Name, room.Capacity, room.Floor))
            .ToListAsync(cancellationToken);

        return new PaginatedResult<RoomDto>(
            items, new PagingInfo(paging.PageNumber, paging.PageSize, totalPages, totalItems));
    }
}
