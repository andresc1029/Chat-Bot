using FastFoodBot.Api.Models;

namespace FastFoodBot.Api.Services;

public sealed class MenuService : IMenuService
{
    public IReadOnlyList<MenuItem> Items { get; } =
    [
        new(1, "Hamburguesa clásica", 12000),
        new(2, "Perro caliente", 10000),
        new(3, "Papas fritas", 6000),
        new(4, "Gaseosa", 4000),
        new(5, "Agua", 3000)
    ];
}
