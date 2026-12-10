using System.Text.Json;
using FastFoodBot.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FastFoodBot.Api.Controllers;

[ApiController]
[Route("webhook")]
public sealed class WebhookController(
    IOrderConversationService conversationService,
    IEvolutionApiClient evolutionApiClient,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Receive(
        [FromBody] JsonElement payload,
        CancellationToken cancellationToken)
    {
        if (payload.ValueKind != JsonValueKind.Object)
        {
            return NoContent();
        }

        Console.WriteLine($"[WEBHOOK JSON] {payload.GetRawText()}");

        if (!TryGetString(payload, "event", out var eventName) ||
            !string.Equals(eventName, "messages.upsert", StringComparison.OrdinalIgnoreCase))
        {
            return NoContent();
        }

        if (!payload.TryGetProperty("data", out var data) ||
            data.ValueKind != JsonValueKind.Object)
        {
            return NoContent();
        }

        if (data.TryGetProperty("key", out var key) &&
            key.ValueKind == JsonValueKind.Object &&
            key.TryGetProperty("fromMe", out var fromMe) &&
            fromMe.ValueKind == JsonValueKind.True)
        {
            return NoContent();
        }

        var botPhoneNumber = ExtractPhoneDigits(configuration["BOT_PHONE_NUMBER"]);
        var recipientTarget = ResolveRecipientTarget(data, botPhoneNumber);
        var message = GetMessageText(data);

        if (string.IsNullOrWhiteSpace(recipientTarget) || string.IsNullOrWhiteSpace(message))
        {
            return NoContent();
        }

        Console.WriteLine($"[Webhook] Destino: {recipientTarget} | Texto: {message}");

        var reply = conversationService.ProcessMessage(recipientTarget, message);
        await evolutionApiClient.SendTextAsync(recipientTarget, reply, cancellationToken);
        return Ok();
    }

    private static string? ResolveRecipientTarget(JsonElement data, string? botPhoneNumber)
    {
        string[] dataSenderFields = ["senderPn", "participantPn", "participant"];
        foreach (var field in dataSenderFields)
        {
            var phone = TryReadValidPhone(data, field, botPhoneNumber);
            if (phone is not null)
            {
                return phone;
            }
        }

        string? lidFallback = null;

        if (data.TryGetProperty("key", out var key) && key.ValueKind == JsonValueKind.Object)
        {
            var altPhone = TryReadValidPhone(key, "remoteJidAlt", botPhoneNumber);
            if (altPhone is not null)
            {
                return altPhone;
            }

            var remotePhone = TryReadValidPhone(key, "remoteJid", botPhoneNumber);
            if (remotePhone is not null)
            {
                return remotePhone;
            }

            if (TryGetString(key, "remoteJid", out var rawRemoteJid) &&
                IsLid(rawRemoteJid!) &&
                !IsBotIdentifier(rawRemoteJid!, botPhoneNumber))
            {
                lidFallback = rawRemoteJid!.Trim();
            }
        }

        return lidFallback;
    }

    private static string? TryReadValidPhone(
        JsonElement element,
        string propertyName,
        string? botPhoneNumber)
    {
        if (!TryGetString(element, propertyName, out var rawValue) || IsLid(rawValue!))
        {
            return null;
        }

        var digits = ExtractPhoneDigits(rawValue);
        if (digits is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(botPhoneNumber) && digits == botPhoneNumber)
        {
            return null;
        }

        return digits;
    }

    private static bool IsBotIdentifier(string rawValue, string? botPhoneNumber)
    {
        if (string.IsNullOrWhiteSpace(botPhoneNumber))
        {
            return false;
        }

        var digits = ExtractPhoneDigits(rawValue);
        return digits is not null && digits == botPhoneNumber;
    }

    private static bool IsLid(string value) =>
        value.Contains("@lid", StringComparison.OrdinalIgnoreCase);

    private static string? ExtractPhoneDigits(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var identifier = value.Split('@', 2)[0];
        var digits = new string(identifier.Where(char.IsDigit).ToArray());
        return digits.Length is >= 7 and <= 15 ? digits : null;
    }

    private static string? GetMessageText(JsonElement data)
    {
        if (!data.TryGetProperty("message", out var message) ||
            message.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        if (TryGetString(message, "conversation", out var text))
        {
            return text;
        }

        if (message.TryGetProperty("extendedTextMessage", out var extendedText) &&
            TryGetString(extendedText, "text", out text))
        {
            return text;
        }

        return null;
    }

    private static bool TryGetString(JsonElement element, string propertyName, out string? value)
    {
        value = null;
        if (element.ValueKind != JsonValueKind.Object ||
            !element.TryGetProperty(propertyName, out var property) ||
            property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString();
        return !string.IsNullOrWhiteSpace(value);
    }
}