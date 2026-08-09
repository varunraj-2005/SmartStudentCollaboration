namespace VSBians.API.Helpers;

/// <summary>
/// Helpers for normalizing pagination query parameters.
/// </summary>
public static class PaginationHelper
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static int NormalizePage(int page)
        => Math.Max(1, page);

    public static int NormalizePageSize(int pageSize)
        => Math.Clamp(pageSize, 1, MaxPageSize);

    public static int CalculateSkip(int page, int pageSize)
        => (NormalizePage(page) - 1) * NormalizePageSize(pageSize);
}
