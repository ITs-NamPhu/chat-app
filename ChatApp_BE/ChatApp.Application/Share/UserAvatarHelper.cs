namespace ChatApp.Application.Share
{
    public static class UserAvatarHelper
    {
        public const string DefaultUserAvatarPath = "/images/default-user-avatar.png";
        public const string DefaultGroupAvatarPath = "/images/default-group-avatar.png";
        public const string FilesRoutePrefix = "/api/v1/files/";

        public static string GetUserAvatarUrl(string? avatarUrl)
        {
            return Resolve(avatarUrl, DefaultUserAvatarPath);
        }

        public static string GetGroupAvatarUrl(string? avatarUrl)
        {
            return Resolve(avatarUrl, DefaultGroupAvatarPath);
        }

        public static string? ResolveToAppUrl(string? avatarUrl)
        {
            if (string.IsNullOrWhiteSpace(avatarUrl))
            {
                return null;
            }

            return ToAppPath(avatarUrl.Trim());
        }

        private static string Resolve(string? avatarUrl, string defaultPath)
        {
            if (string.IsNullOrWhiteSpace(avatarUrl))
            {
                return defaultPath;
            }

            return ToAppPath(avatarUrl.Trim());
        }

        private static string ToAppPath(string value)
        {
            if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                return value;
            }

            // Already-resolved app file URL or any existing web-root-relative/local path.
            if (value.StartsWith("/"))
            {
                return value;
            }

            if (value.StartsWith("api/v1/files/", StringComparison.OrdinalIgnoreCase))
            {
                return "/" + value;
            }

            // S3/object-storage key (e.g. "avatars/abc.png") -> stable app URL.
            return FilesRoutePrefix + value.TrimStart('/');
        }
    }
}
