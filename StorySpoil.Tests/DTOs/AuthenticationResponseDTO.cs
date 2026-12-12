using System.Text.Json.Serialization;

namespace StorySpoil.Tests.DTOs;

internal sealed class AuthenticationResponseDTO
{
    [JsonPropertyName("accessToken")]
    public string? AccessToken { get; init; }
}
