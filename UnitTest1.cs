using RestSharp;
using RestSharp.Authenticators;
using SpoilStoryExam.DTO;
using System.Net;
using System.Text.Json;

namespace SpoilStoryExam.Tests
{
    public class Tests
    {
        private const string BaseUrl = "http://144.91.123.158:100";

        private static RestClient? client;
        private static string? lastCreatedStoryId;


        [OneTimeSetUp]
        public async Task Authenticate()
        {
            string? userName = Environment.GetEnvironmentVariable("SPOILSTORY_TEST_USERNAME");
            string? password = Environment.GetEnvironmentVariable("SPOILSTORY_TEST_PASSWORD");
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password))
            {
                Assert.Ignore("Set SPOILSTORY_TEST_USERNAME and SPOILSTORY_TEST_PASSWORD to run API integration tests.");
            }

            var loginClient = new RestClient(BaseUrl);
            var loginRequest = new RestRequest("/api/User/Authentication", Method.Post);
            loginRequest.AddJsonBody(new
            {
                userName = userName,
                password = password,
            });
            RestResponse loginResponse = await loginClient.ExecuteAsync(loginRequest);

            Assert.That(loginResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), "Authentication failed");
            Assert.That(loginResponse.Content, Is.Not.Null.And.Not.Empty, "Authentication response data is null or empty");

            using JsonDocument document = JsonDocument.Parse(loginResponse.Content!);
            string token = document.RootElement.GetProperty("accessToken").GetString()
                ?? throw new InvalidOperationException("Authentication response did not contain a valid access token.");

            Assert.That(token, Is.Not.Null.And.Not.Empty, "Access token is null or empty");


            client = new RestClient(new RestClientOptions(BaseUrl)
            {
                Authenticator = new JwtAuthenticator(token)
            });
        }
        [OneTimeTearDown]
        public void DisposeClient()
        {
            client?.Dispose();
        }


        [Test, Order(1)]
        public async Task CreateNewStorySpoiler_WithRequiredFields_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "Test story",
                Description = "Story created by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client!.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created), response.Content);
            Assert.That(response.Data, Is.Not.Null, response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully created!"));
            lastCreatedStoryId = response.Data!.StoryId;
            Assert.That(lastCreatedStoryId, Is.Not.Null.And.Not.Empty);
        }

        [Test, Order(2)]
        public async Task EditStorySpoiler_ThatYouCreated_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Edit/{storyId}", Method.Put);
            request.AddUrlSegment("storyId", lastCreatedStoryId
                ?? throw new InvalidOperationException("No story ID was captured by the create/list tests."));
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited test story",
                Description = "Story edited by an automated test.",
                Url = ""
            });

            RestResponse<ApiResponseDTO> response = await client!.ExecuteAsync<ApiResponseDTO>(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Data, Is.Not.Null, response.Content);
            Assert.That(response.Data!.Msg, Is.EqualTo("Successfully edited"));
        }

        [Test, Order(3)]
        public async Task GetAllStorySpoilers_ShouldReturnNonEmptyArray()
        {
            var request = new RestRequest("/api/Story/All", Method.Get);

            RestResponse response = await client!.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Is.Not.Null.And.Not.Empty);

            using JsonDocument document = JsonDocument.Parse(response.Content!);
            JsonElement stories = document.RootElement;

            Assert.That(stories.ValueKind, Is.EqualTo(JsonValueKind.Array));
            Assert.That(stories.GetArrayLength(), Is.GreaterThan(0));

            lastCreatedStoryId = stories[stories.GetArrayLength() - 1].GetProperty("id").GetString();

            Assert.That(lastCreatedStoryId, Is.Not.Null.And.Not.Empty);
        }

        [Test, Order(4)]
        public async Task DeleteStorySpoiler_ShouldSucceed()
        {
            var request = new RestRequest("/api/Story/Delete/{storyId}", Method.Delete);
            request.AddUrlSegment("storyId", lastCreatedStoryId
                ?? throw new InvalidOperationException("No story ID was captured by the create/list tests."));

            RestResponse response = await client!.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), response.Content);
            Assert.That(response.Content, Does.Contain("Deleted successfully!"));
        }

        [Test, Order(5)]
        public async Task CreateStorySpoiler_WithoutRequiredFields_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Create", Method.Post);
            request.AddJsonBody(new StoryDTO
            {
                Title = "",
                Description = "",
                Url = ""
            });

            RestResponse response = await client!.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
        }

        [Test, Order(6)]
        public async Task EditNonExistingStorySpoiler_ShouldReturnNotFound()
        {
            var request = new RestRequest("/api/Story/Edit/{storyId}", Method.Put);
            request.AddUrlSegment("storyId", "112233");
            request.AddJsonBody(new StoryDTO
            {
                Title = "Edited non-existing story",
                Description = "This story does not exist.",
                Url = ""
            });

            RestResponse response = await client!.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound), response.Content);
            Assert.That(response.Content, Does.Contain("No spoilers..."));
        }

        [Test, Order(7)]
        public async Task DeleteNonExistingStorySpoiler_ShouldReturnBadRequest()
        {
            var request = new RestRequest("/api/Story/Delete/{storyId}", Method.Delete);
            request.AddUrlSegment("storyId", "112233");

            RestResponse response = await client!.ExecuteAsync(request);

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), response.Content);
            Assert.That(response.Content, Does.Contain("Unable to delete this story spoiler!"));
        }
    }
}
