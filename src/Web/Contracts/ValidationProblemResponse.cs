namespace Web.Contracts;

public sealed record ValidationProblemResponse(
    string? Title,
    Dictionary<string, string[]>? Errors,
    string? Detail = null
);