using System.Net;
using System.Text.Json;
using NUnit.Framework;
using RestSharp;
using RestSharp.Authenticators;
using StorySpoil.Tests.DTOs;

namespace StorySpoil.Tests;

[TestFixture]
[NonParallelizable]
public class StoryTests
{
    private const string BaseUrl = "http://144.91.123.158:100/api/";
    private static string? storyId;
    private RestClient client = null!;
    private readonly string title = $"The lost letter {Guid.NewGuid():N}";

    [OneTimeSetUp]
    public async Task Authenticate()
    {
        storyId = null;
        string? userName = Environment.GetEnvironmentVariable("STORY_USERNAME");
        string? password = Environment.GetEnvironmentVariable("STORY_PASSWORD");
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password))
        {
            Assert.Fail("Set STORY_USERNAME and STORY_PASSWORD for the Story Spoil test account.");
        }

        using var loginClient = new RestClient(new RestClientOptions(BaseUrl)
        {
            FollowRedirects = false
        });
        var request = new RestRequest("User/Authentication", Method.Post);
        request.AddJsonBody(new { userName, password });

        // The API echoes credentials. Never write the login response to the test log.
        var response = await loginClient.ExecuteAsync<AuthenticationResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Story Spoil login failed.");
        string token = response.Data?.AccessToken ?? string.Empty;
        Assert.That(string.IsNullOrWhiteSpace(token), Is.False, "The login response has no access token.");

        client = new RestClient(new RestClientOptions(BaseUrl)
        {
            Authenticator = new JwtAuthenticator(token),
            FollowRedirects = false
        });
    }

    [Test, Order(1)]
    public async Task CreateStory_WithRequiredFields_ReturnsCreatedAndStoryId()
    {
        var request = new RestRequest("Story/Create", Method.Post);
        request.AddJsonBody(new StoryDTO
        {
            Title = title,
            Description = "A librarian discovers a letter inside a returned book."
        });

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        storyId = response.Data?.StoryId;
        Assert.That(storyId, Is.Not.Null.And.Not.Empty, "Create must return a storyId.");
        Assert.That(response.Data?.Msg, Is.EqualTo("Successfully created!"));
    }

    [Test, Order(2)]
    public async Task EditCreatedStory_ReturnsOk()
    {
        Assert.That(storyId, Is.Not.Null.And.Not.Empty, "Run the create test first.");
        var request = new RestRequest("Story/Edit/{storyId}", Method.Put);
        request.AddUrlSegment("storyId", storyId!);
        request.AddJsonBody(new StoryDTO
        {
            Title = $"{title} revised",
            Description = "The letter reveals that the librarian wrote the book."
        });

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Data?.Msg, Is.EqualTo("Successfully edited"));
    }

    [Test, Order(3)]
    public async Task GetAllStories_ReturnsNonEmptyArray()
    {
        var request = new RestRequest("Story/All", Method.Get);
        var response = await client.ExecuteAsync(request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(response.Content, Is.Not.Null.And.Not.Empty);
        using var document = JsonDocument.Parse(response.Content!);
        JsonElement stories = document.RootElement;
        Assert.That(stories.ValueKind, Is.EqualTo(JsonValueKind.Array));
        Assert.That(stories.GetArrayLength(), Is.GreaterThan(0));
    }

    [Test, Order(4)]
    public async Task DeleteCreatedStory_ReturnsOk()
    {
        Assert.That(storyId, Is.Not.Null.And.Not.Empty, "Run the create test first.");
        var request = new RestRequest("Story/Delete/{storyId}", Method.Delete);
        request.AddUrlSegment("storyId", storyId!);

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        storyId = null;
        Assert.That(response.Data?.Msg, Is.EqualTo("Deleted successfully!"));
    }

    [Test, Order(5)]
    public async Task CreateStory_WithoutTitleAndDescription_ReturnsBadRequest()
    {
        var request = new RestRequest("Story/Create", Method.Post);
        request.AddJsonBody(new { url = "" });

        var response = await client.ExecuteAsync(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test, Order(6)]
    public async Task EditStory_WithNonExistingId_ReturnsNotFound()
    {
        var request = new RestRequest("Story/Edit/{storyId}", Method.Put);
        request.AddUrlSegment("storyId", Guid.NewGuid().ToString());
        request.AddJsonBody(new StoryDTO
        {
            Title = "Missing story",
            Description = "This edit targets a story that does not exist."
        });

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
        Assert.That(response.Data?.Msg, Is.EqualTo("No spoilers..."));
    }

    [Test, Order(7)]
    public async Task DeleteStory_WithNonExistingId_ReturnsBadRequest()
    {
        var request = new RestRequest("Story/Delete/{storyId}", Method.Delete);
        request.AddUrlSegment("storyId", Guid.NewGuid().ToString());

        var response = await client.ExecuteAsync<ApiResponseDTO>(request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(response.Data?.Msg, Is.EqualTo("Unable to delete this story spoiler!"));
    }

    [OneTimeTearDown]
    public async Task CleanUp()
    {
        try
        {
            // Only retry cleanup for an ID returned by this run's successful POST.
            if (!string.IsNullOrWhiteSpace(storyId))
            {
                var request = new RestRequest("Story/Delete/{storyId}", Method.Delete);
                request.AddUrlSegment("storyId", storyId);
                var response = await client.ExecuteAsync(request);
                Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Story cleanup failed.");
            }
        }
        finally
        {
            storyId = null;
            client?.Dispose();
        }
    }
}
