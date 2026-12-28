using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Options;
using ChatApp.Infrastructure.Storeage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ChatApp.Domain.InterfacesRepo;
using ChatApp.Infrastructure.Repositories;
using Npgsql;

using ChatApp.Application.InterfacesCommon;
using ChatApp.Application.InterfacesService;
using ChatApp.Infrastructure.Services;

using ChatApp.Application.Features;
using ChatApp.Application.DTOs.Auth;
using ChatApp.Application.DTOs.User;
using ChatApp.Application.Mappings;
using ChatApp.Application.Validators;

using FluentValidation;
using Amazon.S3;
using Amazon;

namespace ChatApp.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // limit connection pool
            var poolOptions = configuration.GetSection(DatabasePoolOptions.SectionName)
                .Get<DatabasePoolOptions>() ?? new DatabasePoolOptions();
            poolOptions.Validate();

            var connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu connection string 'DefaultConnection'.");

            var npgsqlBuilder = new NpgsqlConnectionStringBuilder(connectionString)
            {
                MinPoolSize = poolOptions.MinPoolSize,
                MaxPoolSize = poolOptions.MaxPoolSize,
                ConnectionIdleLifetime = poolOptions.ConnectionIdleLifetimeSeconds,
                ConnectionPruningInterval = poolOptions.ConnectionPruningIntervalSeconds,
                Timeout = poolOptions.ConnectionTimeoutSeconds,
                CommandTimeout = poolOptions.CommandTimeoutSeconds
            };

            // đăng ký connection pool
            services.AddDbContextPool<ChatDbContext>(
                options => options.UseNpgsql(
                    npgsqlBuilder.ConnectionString,
                    b => b.MigrationsAssembly(typeof(ChatDbContext).Assembly.FullName) // Chỉ định nơi chứaa file Migration
                ),
                poolOptions.DbContextPoolSize);

            // DI repo
            services.AddScoped<IAuthRepo, AuthRepository>();
            services.AddScoped<IUserRepo, UserRepository>();
            services.AddScoped<IConversation, ConversationRepository>();
            services.AddScoped<IMessageRepo, MessageRepository>();

            // Redis cache cho unread count
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = configuration.GetConnectionString("Redis");
            });

            //DI service
            services.AddScoped<IUnreadCountCache, RedisUnreadCountCache>();
            services.AddScoped<IPasswordHasher, PasswordHasher>();
            services.AddScoped<IJwtTokenGenerator, JwtTokenGenerator>();

            var s3Options = configuration.GetSection(AwsS3Options.SectionName).Get<AwsS3Options>() ?? new AwsS3Options();
            services.AddSingleton<IAmazonS3>(_ =>
            {
                AWSConfigsS3.UseSignatureVersion4 = true;
                var config = new AmazonS3Config
                {
                    ForcePathStyle = s3Options.ForcePathStyle,
                    SignatureVersion = "4"
                };

                if (!string.IsNullOrWhiteSpace(s3Options.Region))
                {
                    config.RegionEndpoint = RegionEndpoint.GetBySystemName(s3Options.Region);
                }

                if (!string.IsNullOrWhiteSpace(s3Options.ServiceURL))
                {
                    config.ServiceURL = s3Options.ServiceURL;
                }

                if (!string.IsNullOrWhiteSpace(s3Options.AccessKey) && !string.IsNullOrWhiteSpace(s3Options.SecretKey))
                {
                    return new AmazonS3Client(s3Options.AccessKey, s3Options.SecretKey, config);
                }

                return new AmazonS3Client(config);
            });
            services.AddScoped<IRefreshTokenHasher, Sha256RefreshTokenHasher>();
            services.AddScoped<IRefreshTokenSettings, RefreshTokenSettings>();

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IConversationService, ConversationService>();

            // DI validators
            services.AddScoped<IValidator<RegisterRequestDTO>, RegisterRequestValidator>();
            services.AddScoped<IValidator<UserUpdateRequestDTO>, UserUpdateRequestValidator>();
            services.AddScoped<IValidator<UserAvatarUpdateRequestDTO>, UserAvatarUpdateRequestValidator>();

            // DI mapper 
            services.AddScoped<IAuthMapper, AuthMapper>();
            services.AddScoped<IMessageMapper, MessageMapper>();
            services.AddScoped<IConversationMapper, ConversationMapper>();
            services.AddScoped<IUserMapper, UserMapper>();

            return services;
        }

        private const string StorageProviderConfigKey = "Storage:Provider";

        public static IServiceCollection AddFileStorage(
            this IServiceCollection services,
            IConfiguration configuration,
            IHostEnvironment environment)
        {
            var configuredProvider = configuration[StorageProviderConfigKey];

            if (string.IsNullOrWhiteSpace(configuredProvider))
            {
                return environment.IsDevelopment()
                    ? services.AddSingleton<IFileStorageService, LocalFileStorageService>()
                    : services.AddS3FileStorage(configuration);
            }

            var normalized = configuredProvider.Trim();
            if (string.Equals(normalized, "Local", StringComparison.OrdinalIgnoreCase))
            {
                return services.AddSingleton<IFileStorageService, LocalFileStorageService>();
            }

            if (string.Equals(normalized, "S3", StringComparison.OrdinalIgnoreCase))
            {
                return services.AddS3FileStorage(configuration);
            }

            throw new InvalidOperationException(
                $"Invalid '{StorageProviderConfigKey}' value '{configuredProvider}'. Use 'Local' or 'S3'.");
        }

        private static IServiceCollection AddS3FileStorage(
            this IServiceCollection services,
            IConfiguration configuration)
        {
            services.AddOptions<AwsS3Options>()
                .Bind(configuration.GetSection(AwsS3Options.SectionName))
                .Validate(o => !string.IsNullOrWhiteSpace(o.BucketName),
                    "AwsS3:BucketName is required when Storage:Provider is S3.")
                .Validate(o => !string.IsNullOrWhiteSpace(o.Region),
                    "AwsS3__Region là bắt buộc.")
                .ValidateOnStart();

            return services.AddSingleton<IFileStorageService, S3StorageService>();
        }
    }
}
