namespace ChatApp.Infrastructure.Storeage
{
    public class AwsS3Options
    {
        public const string SectionName = "AwsS3";

        public string BucketName { get; set; } = string.Empty;
        public string Region { get; set; } = string.Empty;
        public string ServiceURL { get; set; } = string.Empty;
        public string AccessKey { get; set; } = string.Empty;
        public string SecretKey { get; set; } = string.Empty;
        public bool ForcePathStyle { get; set; } = true;
    }
}
