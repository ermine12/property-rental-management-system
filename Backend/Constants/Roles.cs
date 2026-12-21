namespace Dwelio.API.Constants;

/// <summary>
/// Shared role constants. Use these everywhere – do not inline string literals.
/// These match the exact values stored in Users.Role and enforced by the CHECK constraint.
/// </summary>
public static class Roles
{
    public const string Admin  = "Administrator";
    public const string Owner  = "Property Owner";
    public const string Tenant = "Tenant";
}
