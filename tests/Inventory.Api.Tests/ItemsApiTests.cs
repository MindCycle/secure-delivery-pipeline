using System.Net;
using System.Net.Http.Json;
using Inventory.Api;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Inventory.Api.Tests;

public sealed class ItemsApiTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task HealthReportsHealthy()
    {
        var response = await _client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AddedItemCanBeReadBack()
    {
        var created = await _client.PostAsJsonAsync("/items", new NewItem("Cable ties", 40), TestContext.Current.CancellationToken);
        var item = await created.Content.ReadFromJsonAsync<Item>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(item);

        var read = await _client.GetFromJsonAsync<Item>($"/items/{item.Id}", TestContext.Current.CancellationToken);
        Assert.Equal(item, read);
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("Gloves", -1)]
    public async Task InvalidItemIsRejected(string name, int quantity)
    {
        var response = await _client.PostAsJsonAsync("/items", new NewItem(name, quantity), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task UnknownItemIsNotFound()
    {
        var response = await _client.GetAsync(new Uri("/items/999999", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
