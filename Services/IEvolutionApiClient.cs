namespace FastFoodBot.Api.Services;

public interface IEvolutionApiClient
{
    Task SendTextAsync(string phoneNumber, string text, CancellationToken cancellationToken);
}
