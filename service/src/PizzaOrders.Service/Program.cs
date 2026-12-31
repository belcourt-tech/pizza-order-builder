using PizzaOrders.Data;
using PizzaOrders.Menus;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton(services =>
    new Database(services.GetRequiredService<IConfiguration>().GetConnectionString("Orders")!));
builder.Services.AddSingleton<IMenuRepository, SqliteMenuRepository>();

var app = builder.Build();
app.Services.GetRequiredService<Database>().Initialize();
app.MapControllers();
app.Run();
