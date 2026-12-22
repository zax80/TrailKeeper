using System.Net;
using System.Text;

namespace TrailKeeper.Services.Tests;

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly HttpStatusCode statusCode;
    private readonly string content;

    public StubHttpMessageHandler(HttpStatusCode statusCode, string content)
    {
        this.statusCode = statusCode;
        this.content = content;
    }

    public List<Uri> Requests { get; } = new();

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Requests.Add(request.RequestUri!);

        return Task.FromResult(new HttpResponseMessage(statusCode)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        });
    }
}