using System.Net.Http.Headers;
using Economist.Messaging;

namespace Economist.Http;

public sealed class ServiceAccessTokenHandler : DelegatingHandler
{
    private readonly ServiceTokenProvider _tokenProvider;

    public ServiceAccessTokenHandler(ServiceTokenProvider tokenProvider)
    {
        _tokenProvider = tokenProvider;
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = await _tokenProvider.GetTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        CorrelationContext.AddToRequest(request);
        return await base.SendAsync(request, cancellationToken);
    }
}
