namespace TaskManagement.Domain.Enums;

public enum ProjectRole
{
    Owner, //Promote/demote Members/Admins + transfer ownership
    Admin, //Promote/demote Members only
    Member //Cannot change roles
}
