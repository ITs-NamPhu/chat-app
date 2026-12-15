using ChatApp.Domain.Enums;

namespace ChatApp.Application.Share
{
    public static class AppRoles
    {
        public const string Admin = nameof(SystemRole.Admin);
        public const string Member = nameof(SystemRole.Member);
        public const string AdminOrMember = Admin + "," + Member;
    }
}
