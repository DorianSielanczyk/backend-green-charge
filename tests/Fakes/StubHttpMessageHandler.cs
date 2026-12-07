using System.Net;
using System.Text;

namespace GreenCharge.API.Tests.Fakes;

// fake HttpMessageHandler used by client tests (fake message simulation)
public class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> respond;

    public Uri? LastRequestUri { get; private set; }

    public StubHttpMessageHandler(HttpStatusCode status, string content)
        : this(_ => new HttpResponseMessage(status)
        {
            Content = new StringContent(content, Encoding.UTF8, "application/json")
        })
    {
    }

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        this.respond = respond;

    public static StubHttpMessageHandler Throwing(Exception exception) =>
        new(_ => throw exception);

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        LastRequestUri = request.RequestUri;

        return Task.FromResult(respond(request));
    }
}
