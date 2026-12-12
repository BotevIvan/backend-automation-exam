using System.Text.Json.Serialization;

namespace StorySpoil.Tests.DTOs;

internal sealed class StoryDTO
{
    [JsonPropertyName("title")]
    public required string Title { get; init; }

    [JsonPropertyName("description")]
    public required string Description { get; init; }

    [JsonPropertyName("url")]
    public string? Url { get; init; } = "";
}
