namespace VemedERP.Api.Security;

public static class VemedRoles
{
    public const string Employee = "Employee";
    public const string HR = "HR";
    public const string Management = "Management";
    public const string Admin = "Admin";
    public const string SuperAdmin = "SuperAdmin";
    public const string AdminAccess = Admin + "," + SuperAdmin;
    public const string HrManagementAdmin = HR + "," + Management + "," + AdminAccess;
    public const string HrAdmin = HR + "," + AdminAccess;
}
