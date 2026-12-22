namespace ChatApp.Application.Share
{
    public static class MediaValidationRules
    {
        public const long MaxImageBytes = 5 * 1024 * 1024;
        public const long MaxVideoBytes = 50 * 1024 * 1024;

        private static readonly IReadOnlyDictionary<string, (string Extension, bool IsVideo)> Types =
            new Dictionary<string, (string Extension, bool IsVideo)>(StringComparer.OrdinalIgnoreCase)
            {
                ["image/jpeg"] = (".jpg", false),
                ["image/png"] = (".png", false),
                ["image/gif"] = (".gif", false),
                ["image/webp"] = (".webp", false),
                ["video/mp4"] = (".mp4", true),
                ["video/webm"] = (".webm", true),
                ["video/quicktime"] = (".mov", true)
            };

        public static (string ContentType, string Extension) Validate(string? contentType, long fileSize)
        {
            var normalized = (contentType ?? string.Empty).Trim().ToLowerInvariant();
            if (normalized.Length == 0)
            {
                throw new ArgumentException("Content-Type không được để trống.");
            }

            if (!Types.TryGetValue(normalized, out var type))
            {
                throw new ArgumentException($"Định dạng file không được hỗ trợ: {normalized}");
            }

            if (fileSize <= 0)
            {
                throw new ArgumentException("Kích thước file không hợp lệ.");
            }

            var maxBytes = type.IsVideo ? MaxVideoBytes : MaxImageBytes;
            if (fileSize > maxBytes)
            {
                var kind = type.IsVideo ? "Video" : "Ảnh";
                throw new ArgumentException($"{kind} vượt quá kích thước tối đa {maxBytes / (1024 * 1024)}MB.");
            }

            return (normalized, type.Extension);
        }
    }
}
