namespace WMS.Application.Common;

/// <summary>Canonical RBAC role names. Used for [Authorize(Roles = ...)] and seeding.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Approver = "Approver";
    public const string Operator = "Operator";
    public const string Viewer = "Viewer";

    public static readonly string[] All = { Admin, Approver, Operator, Viewer };
}
