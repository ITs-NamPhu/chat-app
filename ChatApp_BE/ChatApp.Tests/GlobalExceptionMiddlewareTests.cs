using ChatApp.WebApi.Middlewares;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChatApp.Tests;

public class GlobalExceptionMiddlewareTests
{
    [Fact]
    public async Task InvokeAsync_maps_NotSupportedException_to_400_with_message()
    {
        var middleware = new GlobalExceptionMiddleware(
            _ => throw new NotSupportedException("Presigned chỉ hỗ trợ S3"),
            NullLogger<GlobalExceptionMiddleware>.Instance);
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(context);

        Assert.Equal(400, context.Response.StatusCode);
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();
        using var doc = System.Text.Json.JsonDocument.Parse(body);
        Assert.Equal(400, doc.RootElement.GetProperty("ec").GetInt32());
        Assert.Equal("Presigned chỉ hỗ trợ S3", doc.RootElement.GetProperty("em").GetString());
    }
}
