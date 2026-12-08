namespace CrossApp.Contracts;

public sealed record ProductResponse(
    string Id,
    string Sku,
    string Name,
    string Unit,
    int Quantity);
