using IdentityRbacCore.Models;
using Microsoft.EntityFrameworkCore;

namespace IdentityRbacCore.Services;

public static class PagedListExtensions
{
    // Legge dal database solo le righe della pagina richiesta. Il numero di righe per pagina
    // e' la chiave "PageSize" della configurazione.
    public static async Task<PagedList<T>> ToPagedListAsync<T>(this IQueryable<T> source, int? page,
        IConfiguration configuration, string? sortOrder, string? currentFilter)
    {
        int pageSize = Math.Max(1, configuration.GetValue("PageSize", 5));
        int pageNumber = Math.Max(1, page ?? 1);
        int total = await source.CountAsync();
        var items = await source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PagedList<T>(items, total, pageNumber, pageSize)
        {
            SortOrder = sortOrder,
            CurrentFilter = currentFilter
        };
    }
}
