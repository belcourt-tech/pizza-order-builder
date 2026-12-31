using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using PizzaOrders.Api;
using PizzaOrders.Data;
using PizzaOrders.Menus;
using PizzaOrders.Orders;
using PizzaOrders.Pricing;

var builder = WebApplication.CreateBuilder(args);

// Statuses and kinds travel as names. Controllers and the error handler each have their own JSON settings.
var enumNames = new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false);
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(enumNames));
builder.Services
    .AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(enumNames))
    .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = _ =>
        new BadRequestObjectResult(CustomerErrorHandler.Problem(
            400, "unreadable_request", "We couldn't read that request. Check that every value has the right format.")));
builder.Services.AddExceptionHandler<CustomerErrorHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton(services =>
    new Database(services.GetRequiredService<IConfiguration>().GetConnectionString("Orders")!));
builder.Services.AddSingleton<IMenuRepository, SqliteMenuRepository>();
builder.Services.AddSingleton<IOrderRepository, SqliteOrderRepository>();
builder.Services.AddSingleton<PriceCalculator>();
builder.Services.AddSingleton<PromoRuleFactory>();
builder.Services.AddSingleton<OrderDescriber>();
builder.Services.AddSingleton<QuoteService>();
builder.Services.AddSingleton<OrderService>();
builder.Services.AddSingleton<KitchenService>();
builder.Services.AddSingleton(TimeProvider.System);

var app = builder.Build();
app.Services.GetRequiredService<Database>().Initialize();

app.UseExceptionHandler();
app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();
app.Run();
