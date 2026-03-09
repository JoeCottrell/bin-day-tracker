namespace BinDay.Api.Models;

public record BinCollection(
    string BinType,
    string Colour,
    string NextCollectionDate,
    string? Icon
);

public record BinCollectionResult(
    bool Success,
    string? Error,
    List<BinCollection>? Collections
);
