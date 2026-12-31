using PizzaOrders.Data;
using PizzaOrders.Menus;
using PizzaOrders.Orders;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSingleton(services =>
    new Database(services.GetRequiredService<IConfiguration>().GetConnectionString("Orders")!));
builder.Services.AddSingleton<IMenuRepository, SqliteMenuRepository>();
builder.Services.AddSingleton<IOrderRepository, SqliteOrderRepository>();

var app = builder.Build();
app.Services.GetRequiredService<Database>().Initialize();
app.MapControllers();
app.Run();
