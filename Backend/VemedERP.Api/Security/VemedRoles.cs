namespace VemedERP.Api.Security;

public static class VemedRoles
{
    public const string Employee = "Employee";
    public const string HR = "HR";
    public const string Management = "Management";
    public const string Admin = "Admin";
    public const string HrManagementAdmin = HR + "," + Management + "," + Admin;
    public const string HrAdmin = HR + "," + Admin;
}
