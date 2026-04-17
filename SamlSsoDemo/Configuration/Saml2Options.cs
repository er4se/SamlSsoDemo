namespace SamlSsoDemo.Configuration;

public sealed class Saml2Options
{
    public const string SectionName = "Saml2";

    public string EntityId { get; init; } = string.Empty;

    public string ReturnUrl { get; init; } = string.Empty;

    public string IdPMetadata { get; init; } = string.Empty;
}
