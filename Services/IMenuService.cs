using FastFoodBot.Api.Models;

namespace FastFoodBot.Api.Services;

public interface IMenuService
{
    IReadOnlyList<MenuItem> Items { get; }
}
