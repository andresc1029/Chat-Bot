using System.Net.Http.Json;

namespace FastFoodBot.Api.Services;

public sealed class EvolutionApiClient(HttpClient httpClient, IConfiguration configuration) : IEvolutionApiClient
{
    public async Task SendTextAsync(
        string phoneNumber,
        string text,
        CancellationToken cancellationToken)
    {
        var baseUrl = GetRequiredSetting("EVOLUTION_API_URL").TrimEnd('/');
        var apiKey = GetRequiredSetting("EVOLUTION_API_KEY");
        var instanceName = GetRequiredSetting("INSTANCE_NAME");

        try
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Post,
                $"{baseUrl}/message/sendText/{Uri.EscapeDataString(instanceName)}");
            request.Headers.Add("apikey", apiKey);
            request.Content = JsonContent.Create(new SendTextRequest(phoneNumber, text));

            using var response = await httpClient.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[DEV - EvolutionApi no disponible] Para {phoneNumber}: {text} | Error: {ex.Message}");
        }
    }

    private string GetRequiredSetting(string name) =>
        configuration[name] is { Length: > 0 } value
            ? value
            : throw new InvalidOperationException($"La variable de entorno {name} es obligatoria.");

    private sealed record SendTextRequest(string Number, string Text);
}