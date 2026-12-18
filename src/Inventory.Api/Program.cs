using Inventory.Api;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<ItemStore>();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.MapHealthChecks("/health");

var items = app.MapGroup("/items");
items.MapGet("/", (ItemStore store) => store.All());
items.MapGet("/{id:int}", (int id, ItemStore store) =>
    store.Find(id) is { } item ? Results.Ok(item) : Results.NotFound());
items.MapPost("/", (NewItem input, ItemStore store) =>
{
    if (string.IsNullOrWhiteSpace(input.Name) || input.Quantity < 0)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["item"] = ["Name is required and quantity cannot be negative."],
        });
    }

    var item = store.Add(input.Name.Trim(), input.Quantity);
    return Results.Created($"/items/{item.Id}", item);
});

await app.RunAsync().ConfigureAwait(false);

/// <summary>Lets the integration tests start the app in memory.</summary>
public partial class Program;
