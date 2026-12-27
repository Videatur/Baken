namespace Baken.Api.Security;

/// <summary>App roles declared on the Entra ID app registration. Each customer assigns them to its own people.</summary>
public static class Roles
{
    /// <summary>Responsible for compliance: assessment, suppliers, action plan and company profile, and incidents too.</summary>
    public const string Officer = "Compliance.Officer";

    /// <summary>Handles incidents: IT staff or an external IT partner.</summary>
    public const string Responder = "Incident.Responder";

    /// <summary>Reads everything, the audit trail included, and changes nothing.</summary>
    public const string Auditor = "Compliance.Auditor";

    /// <summary>Application role for the managed identity of the function app.</summary>
    public const string Automation = "Baken.Automation";
}
