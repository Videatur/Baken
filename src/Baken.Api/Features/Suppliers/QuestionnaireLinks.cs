using Baken.Domain.Suppliers;

namespace Baken.Api.Features.Suppliers;

/// <summary>
/// Builds the address of the public questionnaire page. The secret comes after the '#': browsers never send
/// that part to a server, so it doesn't end up in access logs or in the Referer header of another site.
/// </summary>
public sealed class QuestionnaireLinks(IConfiguration configuration)
{
    public string Create(Guid tenantId, InvitationToken token)
    {
        var webAddress = configuration["Web:BaseAddress"] ?? throw new InvalidOperationException("Web:BaseAddress is missing.");
        return $"{webAddress.TrimEnd('/')}/questionnaire#{tenantId}/{token.Value}";
    }
}
