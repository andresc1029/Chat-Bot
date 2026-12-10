using System.Collections.Concurrent;
using System.Globalization;
using FastFoodBot.Api.Models;

namespace FastFoodBot.Api.Services;

public sealed class OrderConversationService(IMenuService menuService) : IOrderConversationService
{
    private readonly ConcurrentDictionary<string, ConversationState> _conversations = new();

    public string ProcessMessage(string phoneNumber, string message)
    {
        var state = _conversations.GetOrAdd(phoneNumber, _ => new ConversationState());

        lock (state.SyncRoot)
        {
            var input = message.Trim();

            if (IsGreeting(input))
            {
                state.Reset();
                return BuildMenuMessage();
            }

            if (state.Step == ConversationStep.AwaitingAddress)
            {
                state.Address = input;
                state.Step = ConversationStep.Completed;
                return BuildOrderSummary(state);
            }

            if (state.Step == ConversationStep.Completed)
            {
                return "Tu pedido ya fue registrado. Escribe HOLA para iniciar un nuevo pedido.";
            }

            if (input.Equals("CONFIRMAR", StringComparison.OrdinalIgnoreCase))
            {
                if (state.Cart.Count == 0)
                {
                    return $"Tu carrito está vacío. Elige un producto:\n{BuildMenuList()}";
                }

                state.Step = ConversationStep.AwaitingAddress;
                return "¿Cuál es tu dirección de entrega?";
            }

            if (int.TryParse(input, out var itemId))
            {
                var item = menuService.Items.FirstOrDefault(menuItem => menuItem.Id == itemId);
                if (item is null)
                {
                    return $"No encontré ese producto. Elige un número del menú:\n{BuildMenuList()}";
                }

                state.Cart.Add(item);
                return $"Agregué {item.Name} ({FormatPrice(item.Price)}). ¿Deseas algo más? " +
                    "Escribe el número de otro producto o CONFIRMAR.";
            }

            return $"Escribe HOLA para ver el menú o el número de un producto:\n{BuildMenuList()}";
        }
    }

    private string BuildMenuMessage() =>
        $"¡Hola! Este es nuestro menú:\n{BuildMenuList()}\nEscribe el número del producto que deseas.";

    private string BuildMenuList() =>
        string.Join("\n", menuService.Items.Select(item =>
            $"{item.Id}. {item.Name} - {FormatPrice(item.Price)}"));

    private static string BuildOrderSummary(ConversationState state)
    {
        var lines = state.Cart
            .GroupBy(item => item)
            .Select(group => $"{group.Count()} x {group.Key.Name} - {FormatPrice(group.Key.Price * group.Count())}");
        var total = state.Cart.Sum(item => item.Price);

        return "Resumen de tu pedido:\n" +
            string.Join("\n", lines) +
            $"\nDirección: {state.Address}\nTotal: {FormatPrice(total)}";
    }

    private static string FormatPrice(decimal price) =>
        $"$ {price.ToString("N0", CultureInfo.InvariantCulture)}";

    private static bool IsGreeting(string input) =>
        input.Equals("HOLA", StringComparison.OrdinalIgnoreCase) ||
        input.Equals("BUENAS", StringComparison.OrdinalIgnoreCase) ||
        input.Equals("BUENOS DÍAS", StringComparison.OrdinalIgnoreCase) ||
        input.Equals("BUENAS TARDES", StringComparison.OrdinalIgnoreCase) ||
        input.Equals("BUENAS NOCHES", StringComparison.OrdinalIgnoreCase);

    private sealed class ConversationState
    {
        public object SyncRoot { get; } = new();
        public List<MenuItem> Cart { get; } = [];
        public ConversationStep Step { get; set; }
        public string? Address { get; set; }

        public void Reset()
        {
            Cart.Clear();
            Address = null;
            Step = ConversationStep.AwaitingSelection;
        }
    }

    private enum ConversationStep
    {
        AwaitingSelection,
        AwaitingAddress,
        Completed
    }
}
