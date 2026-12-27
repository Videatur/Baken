using System.Net.Http.Headers;
using Azure.Core;
using Microsoft.Extensions.Configuration;

namespace Baken.Functions;

/// <summary>
/// Adds a token obtained with the function app's managed identity, so there is no secret to store or renew.
/// The identity holds the <c>Baken.Automation</c> app role of the API.
/// </summary>
public sealed class ManagedIdentityTokenHandler(TokenCredential credential, IConfiguration configuration) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var scope = configuration["BakenApi:Scope"] ?? throw new InvalidOperationException("BakenApi:Scope is missing.");
        var token = await credential.GetTokenAsync(new TokenRequestContext([scope]), cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
        return await base.SendAsync(request, cancellationToken);
    }
}

/// <summary>Used on a laptop, where the API runs in demo mode and takes the role from a header.</summary>
public sealed class DemoRoleHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Headers.Add("X-Demo-Role", "Baken.Automation");
        return base.SendAsync(request, cancellationToken);
    }
}
