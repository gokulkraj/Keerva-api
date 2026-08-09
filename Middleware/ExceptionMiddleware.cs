using KeervaBotonics.API.DTOs;
using System.Net;
using System.Text.Json;

namespace KeervaBotonics.API.Middleware
{
    public class ExceptionMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionMiddleware> _logger;

        public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled exception occurred");
                await HandleExceptionAsync(context, ex);
            }
        }

        private static Task HandleExceptionAsync(HttpContext context, Exception exception)
        {
            context.Response.ContentType = "application/json";
            var response = new ApiResponse<string>();

            switch (exception)
            {
                case UnauthorizedAccessException:
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    response = ApiResponse<string>.ErrorResponse("Unauthorized access", new List<string> { "You do not have permission to access this resource" });
                    break;

                case KeyNotFoundException:
                    context.Response.StatusCode = StatusCodes.Status404NotFound;
                    response = ApiResponse<string>.ErrorResponse("Resource not found", new List<string> { exception.Message });
                    break;

                case ArgumentException:
                    context.Response.StatusCode = StatusCodes.Status400BadRequest;
                    response = ApiResponse<string>.ErrorResponse("Invalid argument", new List<string> { exception.Message });
                    break;

                default:
                    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                    response = ApiResponse<string>.ErrorResponse("An unexpected error occurred", new List<string> { "Internal server error" });
                    break;
            }

            return context.Response.WriteAsJsonAsync(response);
        }
    }
}
