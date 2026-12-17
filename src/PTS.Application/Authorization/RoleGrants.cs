namespace PTS.Application.Authorization;

internal static class RoleGrants
{
    public static bool Allows(IReadOnlyCollection<string> roles, string permission)
    {
        // An applicant assignment precludes review, even with a Local Admin assignment.
        if (
            permission == Permissions.Kyc.Approve
            && roles.Any(r => Allows(r, Permissions.Kyc.Apply))
        )
            return false;

        return roles.Any(r => Allows(r, permission));
    }

    public static bool Allows(string role, string permission) =>
        role switch
        {
            "LocalAdmin" => permission
                is Permissions.LocalAdmin.Access
                    or Permissions.Kyc.Approve
                    or Permissions.Kyc.Locations
                    or Permissions.Kyc.ReadFile,
            "Farmer" => permission
                is Permissions.Farmer.Access
                    or Permissions.Kyc.Apply
                    or Permissions.Kyc.Locations
                    or Permissions.Kyc.ReadFile
                    or Permissions.Kyc.Operate,
            "BusinessAccount" => permission
                is Permissions.Kyc.Apply
                    or Permissions.Kyc.Locations
                    or Permissions.Kyc.ReadFile
                    or Permissions.Kyc.Operate,
            "Collector" => permission
                is Permissions.Kyc.Apply
                    or Permissions.Kyc.Locations
                    or Permissions.Kyc.ReadFile,
            "SuperAdmin" => permission
                is Permissions.SuperAdmin.Access
                    or Permissions.Users.Create
                    or Permissions.Users.Read
                    or Permissions.Roles.Read
                    or Permissions.LocalAdmin.Create
                    or Permissions.LocalAdmin.ReadAll
                    or Permissions.Units.Create
                    or Permissions.Units.Update
                    or Permissions.Units.Delete
                    or Permissions.MaterialCategories.Create
                    or Permissions.MaterialCategories.Update
                    or Permissions.MaterialCategories.Delete
                    or Permissions.Materials.Create
                    or Permissions.Materials.Update
                    or Permissions.Materials.Delete,
            _ => false,
        };
}
