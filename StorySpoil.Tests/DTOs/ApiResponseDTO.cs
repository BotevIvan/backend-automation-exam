using System.Text.Json.Serialization;

namespace StorySpoil.Tests.DTOs;

internal sealed class ApiResponseDTO
{
    [JsonPropertyName("msg")]
    public string Msg { get; init; } = string.Empty;

    [JsonPropertyName("storyId")]
    public string? StoryId { get; init; }
}
