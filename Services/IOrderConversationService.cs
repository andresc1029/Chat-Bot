namespace FastFoodBot.Api.Services;

public interface IOrderConversationService
{
    string ProcessMessage(string phoneNumber, string message);
}
