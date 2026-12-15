using ChatApp.Infrastructure.Persistence;
using ChatApp.Infrastructure.Options;
using ChatApp.Infrastructure.Storeage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
                ?? throw new InvalidOperationException("Thi?u connection string 'DefaultConnection'.");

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
                    b => b.MigrationsAssembly(typeof(ChatDbContext).Assembly.FullName) // Ch? d?nh noi ch?a file Migration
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
            services.Configure<AwsS3Options>(configuration.GetSection(AwsS3Options.SectionName));

            // nếu có aws s3 thì sử dụng
            // ngược lại thì chạy local (mặc định)
            var s3Options = configuration.GetSection(AwsS3Options.SectionName).Get<AwsS3Options>() ?? new AwsS3Options();
            if (!string.IsNullOrWhiteSpace(s3Options.BucketName))
            {
                services.AddSingleton<IAmazonS3>(_ =>
                {
                    var config = new AmazonS3Config
                    {
                        ForcePathStyle = s3Options.ForcePathStyle
                    };

                    if (!string.IsNullOrWhiteSpace(s3Options.ServiceURL))
                    {
                        config.ServiceURL = s3Options.ServiceURL;
                    }
                    else if (!string.IsNullOrWhiteSpace(s3Options.Region))
                    {
                        config.RegionEndpoint = RegionEndpoint.GetBySystemName(s3Options.Region);
                    }

                    if (!string.IsNullOrWhiteSpace(s3Options.AccessKey) && !string.IsNullOrWhiteSpace(s3Options.SecretKey))
                    {
                        return new AmazonS3Client(s3Options.AccessKey, s3Options.SecretKey, config);
                    }

                    return new AmazonS3Client(config);
                });
                services.AddScoped<IFileStorageService, S3StorageService>();
            }
            else
            {
                services.AddScoped<IFileStorageService, LocalFileStorageService>();
            }
            services.AddScoped<IRefreshTokenHasher, Sha256RefreshTokenHasher>();
            services.AddScoped<IRefreshTokenSettings, RefreshTokenSettings>();

            services.AddScoped<IAuthService, AuthService>();
            services.AddScoped<IUserService, UserService>();
            services.AddScoped<IMessageService, MessageService>();
            services.AddScoped<IConversationService, ConversationService>();

            // DI validators
            services.AddScoped<IValidator<RegisterRequestDTO>, RegisterRequestValidator>();
            services.AddScoped<IValidator<UserUpdateRequestDTO>, UserUpdateRequestValidator>();

            // DI mapper 
            services.AddScoped<IAuthMapper, AuthMapper>();
            services.AddScoped<IMessageMapper, MessageMapper>();
            services.AddScoped<IConversationMapper, ConversationMapper>();
            services.AddScoped<IUserMapper, UserMapper>();

            return services;
        }
    }
}
