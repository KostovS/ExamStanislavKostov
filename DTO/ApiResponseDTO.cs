using System.Text.Json.Serialization;

namespace SpoilStoryExam.DTO
{
    public class ApiResponseDTO
    {
        private const string V = "StoryId";

        [JsonPropertyName("msg")]
        public string? Msg { get; set; }

        [JsonPropertyName(V)]
        public string? StoryId { get; set; }
    }
}
