// Acceptance Test
// Traces to: L2-001
// Description: Verify one process serves the SPA deep links, the API, and the SignalR hub.

using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace Raffle.Api.Tests;

[Collection("api")]
public class SingleDeployableTests(RaffleApiFactory factory)
{
    [Theory]
    [InlineData("/join")]
    [InlineData("/admin")]
    [InlineData("/draw")]
    public async Task Deep_link_serves_the_spa(string route)
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync(route);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains("<div id=\"root\">", html);
    }

    [Fact]
    public async Task Api_endpoint_responds_from_the_same_process()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/count");

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("count", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Hub_connection_is_established_by_the_same_process()
    {
        var connection = new HubConnectionBuilder()
            .WithUrl(new Uri(factory.Server.BaseAddress, "hub/events"), options =>
            {
                options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
            })
            .Build();

        await connection.StartAsync();
        Assert.Equal(HubConnectionState.Connected, connection.State);
        await connection.DisposeAsync();
    }
}
