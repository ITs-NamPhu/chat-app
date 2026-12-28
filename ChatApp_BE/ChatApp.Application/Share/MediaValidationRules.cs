namespace ChatApp.Application.Share
{
    public static class MediaValidationRules
    {
        public const long MaxImageBytes = 5 * 1024 * 1024;
        public const long MaxVideoBytes = 50 * 1024 * 1024;
        public const long MaxFileBytes = 20 * 1024 * 1024;

        private enum MediaCategory
        {
            Image,
            Video,
            File
        }

        private static readonly IReadOnlyDictionary<string, (string Extension, MediaCategory Category)> Types =
            new Dictionary<string, (string Extension, MediaCategory Category)>(StringComparer.OrdinalIgnoreCase)
            {
                // Ảnh
                ["image/jpeg"] = (".jpg", MediaCategory.Image),
                ["image/png"] = (".png", MediaCategory.Image),
                ["image/gif"] = (".gif", MediaCategory.Image),
                ["image/webp"] = (".webp", MediaCategory.Image),
                // Video
                ["video/mp4"] = (".mp4", MediaCategory.Video),
                ["video/webm"] = (".webm", MediaCategory.Video),
                ["video/quicktime"] = (".mov", MediaCategory.Video),
                // Tài liệu
                ["application/pdf"] = (".pdf", MediaCategory.File),
                ["application/msword"] = (".doc", MediaCategory.File),
                ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"] = (".docx", MediaCategory.File),
                ["application/vnd.ms-excel"] = (".xls", MediaCategory.File),
                ["application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"] = (".xlsx", MediaCategory.File),
                ["application/vnd.ms-powerpoint"] = (".ppt", MediaCategory.File),
                ["application/vnd.openxmlformats-officedocument.presentationml.presentation"] = (".pptx", MediaCategory.File),
                ["text/csv"] = (".csv", MediaCategory.File),
                ["text/plain"] = (".txt", MediaCategory.File),
                ["text/markdown"] = (".md", MediaCategory.File),
                // Code / cấu hình
                ["text/html"] = (".html", MediaCategory.File),
                ["text/css"] = (".css", MediaCategory.File),
                ["text/x-scss"] = (".scss", MediaCategory.File),
                ["text/javascript"] = (".js", MediaCategory.File),
                ["text/jsx"] = (".jsx", MediaCategory.File),
                ["text/x-typescript"] = (".ts", MediaCategory.File),
                ["text/x-tsx"] = (".tsx", MediaCategory.File),
                ["application/json"] = (".json", MediaCategory.File),
                ["application/xml"] = (".xml", MediaCategory.File),
                ["application/yaml"] = (".yaml", MediaCategory.File),
                ["text/x-csharp"] = (".cs", MediaCategory.File),
                ["text/x-java-source"] = (".java", MediaCategory.File),
                ["text/x-python"] = (".py", MediaCategory.File),
                ["text/x-c"] = (".c", MediaCategory.File),
                ["text/x-h"] = (".h", MediaCategory.File),
                ["text/x-cpp"] = (".cpp", MediaCategory.File),
                ["text/x-hpp"] = (".hpp", MediaCategory.File),
                ["text/x-go"] = (".go", MediaCategory.File),
                ["text/x-rust"] = (".rs", MediaCategory.File),
                ["text/x-kotlin"] = (".kt", MediaCategory.File),
                ["text/x-swift"] = (".swift", MediaCategory.File),
                ["text/x-php"] = (".php", MediaCategory.File),
                ["text/x-ruby"] = (".rb", MediaCategory.File),
                ["text/x-vue"] = (".vue", MediaCategory.File),
                ["text/x-svelte"] = (".svelte", MediaCategory.File),
                ["application/sql"] = (".sql", MediaCategory.File),
                ["application/x-sh"] = (".sh", MediaCategory.File),
                ["application/x-bat"] = (".bat", MediaCategory.File),
                ["text/x-powershell"] = (".ps1", MediaCategory.File)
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

            var maxBytes = type.Category switch
            {
                MediaCategory.Image => MaxImageBytes,
                MediaCategory.Video => MaxVideoBytes,
                _ => MaxFileBytes
            };
            if (fileSize > maxBytes)
            {
                var kind = type.Category switch
                {
                    MediaCategory.Image => "Ảnh",
                    MediaCategory.Video => "Video",
                    _ => "Tệp"
                };
                throw new ArgumentException($"{kind} vượt quá kích thước tối đa {maxBytes / (1024 * 1024)}MB.");
            }

            return (normalized, type.Extension);
        }
    }
}
