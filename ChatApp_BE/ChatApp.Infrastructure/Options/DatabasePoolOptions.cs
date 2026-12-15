namespace ChatApp.Infrastructure.Options
{
    public class DatabasePoolOptions
    {
        public const string SectionName = "Database:Pool";

        public int MinPoolSize { get; set; } = 2;
        public int MaxPoolSize { get; set; } = 20;
        public int ConnectionIdleLifetimeSeconds { get; set; } = 300;
        public int ConnectionPruningIntervalSeconds { get; set; } = 10;
        public int ConnectionTimeoutSeconds { get; set; } = 15;
        public int CommandTimeoutSeconds { get; set; } = 30;
        public int DbContextPoolSize { get; set; } = 128;

        public void Validate()
        {
            if (MinPoolSize < 0 || MaxPoolSize < 1 || MinPoolSize > MaxPoolSize)
            {
                throw new InvalidOperationException(
                    $"{SectionName} không hợp lệ: MinPoolSize={MinPoolSize}, MaxPoolSize={MaxPoolSize}.");
            }

            if (DbContextPoolSize < MaxPoolSize)
            {
                throw new InvalidOperationException(
                    $"{SectionName} không hợp lệ: DbContextPoolSize ({DbContextPoolSize}) phải >= MaxPoolSize ({MaxPoolSize}).");
            }
        }
    }
}
