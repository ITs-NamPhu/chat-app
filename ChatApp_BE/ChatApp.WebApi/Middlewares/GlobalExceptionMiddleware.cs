using ChatApp.Application.Common;
using System.Net;
using System.Text.Json;
using ChatApp.Application.Share.CustomException;

namespace ChatApp.WebApi.Middlewares
{
    public class GlobalExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<GlobalExceptionMiddleware> _logger;

        public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context); // Cho phép request chạy tiếp vào Controller/Handler
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Đã xảy ra lỗi không mong muốn: {Message}", ex.Message);
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";

            int statusCode = (int)HttpStatusCode.InternalServerError;
            int errorCode = 999; // Mã lỗi hệ thống chung
            string errorMessage = "Đã xảy ra lỗi ở máy chủ hệ thống.";

            if (exception is UnauthorizedAccessException || exception is UnauthorizedException)
            {
                statusCode = (int)HttpStatusCode.Unauthorized;
                errorCode = 401;
                errorMessage = "Bạn chưa đăng nhập hoặc token đã hết hạn.";
            }
            else if (exception is KeyNotFoundException)
            {
                statusCode = (int)HttpStatusCode.NotFound;
                errorCode = 404;
                errorMessage = exception.Message;
            }
            else if (exception is ArgumentException)
            {
                statusCode = (int)HttpStatusCode.BadRequest;
                errorCode = 400;
                errorMessage = exception.Message;
            }
            else if (exception is NotSupportedException)
            {
                statusCode = (int)HttpStatusCode.BadRequest;
                errorCode = 400;
                errorMessage = exception.Message;
            }

            context.Response.StatusCode = statusCode;

            // Đóng gói thành định dạng { ec, em, dt }
            var response = ApiResponse<object>.Fail(errorCode, errorMessage);

            var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var jsonResponse = JsonSerializer.Serialize(response, options);

            return context.Response.WriteAsync(jsonResponse);
        }
    }
}