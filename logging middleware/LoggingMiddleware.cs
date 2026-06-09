using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Test.Docs.Middleware
{
    public static class Logger
    {
        private static readonly HttpClient client = new HttpClient();
        private const string Token = "cXuqht";
        public static async Task Log(
            string stack,
            string level,
            string package,
            string message)
        {
            try
            {
                var body = new
                {
                    stack = stack,
                    level = level,
                    package = package,
                    message = message
                };

                var json = JsonSerializer.Serialize(body);
                var request =
                    new HttpRequestMessage(
                        HttpMethod.Post,
                        "http://4.224.186.213/evaluation-service/logs"
                    );
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        Token
                    );
                request.Content =
                    new StringContent(
                        json,
                        Encoding.UTF8,
                        "application/json"
                    );
                await client.SendAsync(request);
            }
            catch
            {

            }
        }
    }
}