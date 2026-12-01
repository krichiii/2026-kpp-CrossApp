namespace Web.Contracts;

public sealed record PagedResult<T>(List<T> Items, int Total);
