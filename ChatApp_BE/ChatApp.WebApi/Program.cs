using ChatApp.Infrastructure;
using ChatApp.Infrastructure.Options;
using ChatApp.WebApi.Middlewares;
using ChatApp.Domain.InterfacesRepo;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.Text;

using ChatApp.Application.InterfacesService;
using ChatApp.WebApi.Hubs;

using StackExchange.Redis;

namespace ChatApp.WebApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddInfrastructure(builder.Configuration);
            builder.Services.AddFileStorage(builder.Configuration, builder.Environment);

            var redisConnectionString = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";

            builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
                ConnectionMultiplexer.Connect(redisConnectionString));

            // Add services to the container.
            var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>()
                ?? new[] { "http://localhost:5173", "http://localhost:5000" };

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("ReactPolicy", policy =>
                {
                    policy.WithOrigins(corsOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod();
                });
            });

            builder.Services.AddControllers();
            // Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
            builder.Services.AddOpenApi();

            builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    var jwtSettings = builder.Configuration.GetSection("Jwt");

                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidateAudience = true,
                        ValidateLifetime = true,
                        ValidateIssuerSigningKey = true,
                        ValidIssuer = jwtSettings["Issuer"],
                        ValidAudience = jwtSettings["Audience"],
                        IssuerSigningKey = new SymmetricSecurityKey(
                            Encoding.UTF8.GetBytes(jwtSettings["Key"]!)),
                        ClockSkew = TimeSpan.Zero
                    };

                    options.Events = new JwtBearerEvents
                    {
                        OnMessageReceived = context =>
                        {
                            var accessToken = context.Request.Query["access_token"];
                            if (!string.IsNullOrEmpty(accessToken) &&
                                context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                            {
                                context.Token = accessToken;
                            }

                            return Task.CompletedTask;
                        },
                        OnTokenValidated = async context =>
                        {
                            var userIdValue = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                            var versionValue = context.Principal?.FindFirst("VersionToken")?.Value;

                            if (!long.TryParse(userIdValue, out var userId) ||
                                !int.TryParse(versionValue, out var tokenVersion))
                            {
                                context.Fail("Lỗi xác thực đăng nhập không hợp lệ.");
                                return;
                            }

                            var repository = context.HttpContext.RequestServices
                                .GetRequiredService<IAuthRepo>();

                            var user = await repository.GetUserById(userId);
                            if (user == null || user.VersionToken != tokenVersion)
                            {
                                context.Fail("Vui lòng đăng nhập lại.");
                            }
                        }
                    };
                });

            builder.Services.AddAuthorization();

            builder.Services.AddSignalR()
                .AddStackExchangeRedis(redisConnectionString, options =>
                {
                    options.Configuration.ChannelPrefix = RedisChannel.Literal("ChatApp");
                });

            builder.Services.AddRouting(options =>
            {
                options.LowercaseUrls = true;
                // options.LowercaseQueryStrings = true;
            });

            builder.Services.AddScoped<IChatHub, ChatHub>();

            var app = builder.Build();

            // Connection pool (Npgsql + DbContext pool) được cấu hình trong AddInfrastructure.
            var poolOptions = builder.Configuration.GetSection(DatabasePoolOptions.SectionName)
                .Get<DatabasePoolOptions>() ?? new DatabasePoolOptions();
            app.Logger.LogInformation(
                "DB pool: min={MinPoolSize}, max={MaxPoolSize}, idle={IdleLifetime}s, timeout={Timeout}s, dbContextPool={DbContextPoolSize}",
                poolOptions.MinPoolSize,
                poolOptions.MaxPoolSize,
                poolOptions.ConnectionIdleLifetimeSeconds,
                poolOptions.ConnectionTimeoutSeconds,
                poolOptions.DbContextPoolSize);

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.MapOpenApi();
            }

            app.UseCors("ReactPolicy");

            // Deployed behind the Server 1 LB over plain HTTP; TLS (if added later)
            // is terminated before the app. Redirecting here would send /api and
            // SignalR calls to an unconfigured HTTPS port. Opt in only when the
            // backend is directly served over HTTPS.
            if (builder.Configuration.GetValue("HttpsRedirection:Enabled", false))
            {
                app.UseHttpsRedirection();
            }
            app.UseStaticFiles();

            app.UseMiddleware<GlobalExceptionMiddleware>();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapHub<ChatHub>("/hubs/chat");

            app.MapControllers();

            app.Run();
        }
    }
}
