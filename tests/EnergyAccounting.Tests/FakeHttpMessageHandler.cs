
using System.Net;
using System.Net.Http;

namespace EnergyAccounting.Tests;

//доповнення лр7
// Тестовий замінник сервера, який повертає підготовлену відповідь.
public sealed class FakeHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responseFactory;

    public HttpMethod? RequestMethod { get; private set; }

    public Uri? RequestUri { get; private set; }

    public FakeHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory)
    {
        _responseFactory = responseFactory;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        RequestMethod = request.Method;
        RequestUri = request.RequestUri;

        return Task.FromResult(_responseFactory(request));
    }
}
