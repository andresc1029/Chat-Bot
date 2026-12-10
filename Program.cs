using FastFoodBot.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddSingleton<IMenuService, MenuService>();
builder.Services.AddSingleton<IOrderConversationService, OrderConversationService>();
builder.Services.AddHttpClient<IEvolutionApiClient, EvolutionApiClient>();

var app = builder.Build();

app.UseAuthorization();
app.MapControllers();

app.Run();
