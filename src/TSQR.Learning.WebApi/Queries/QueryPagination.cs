namespace TSQR.Learning.WebApi.Queries;

internal static class QueryPagination
{
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize, int Offset) Normalize(int page, int pageSize)
    {
        var normalizedPage = Math.Max(1, page);
        var normalizedPageSize = Math.Clamp(pageSize, 1, MaxPageSize);
        var offset = (normalizedPage - 1) * normalizedPageSize;

        return (normalizedPage, normalizedPageSize, offset);
    }
}
