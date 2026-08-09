namespace KeervaBotonics.API.Middleware
{
    public class RequestLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestLoggingMiddleware> _logger;

        public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            var correlationId = Guid.NewGuid().ToString();
            context.Items["CorrelationId"] = correlationId;

            var request = context.Request;
            var requestPath = $"{request.Method} {request.Path}{request.QueryString}";

            _logger.LogInformation($"[{correlationId}] Incoming request: {requestPath} from {context.Connection.RemoteIpAddress}");

            var originalBodyStream = context.Response.Body;
            using (var responseBody = new MemoryStream())
            {
                context.Response.Body = responseBody;

                await _next(context);

                var statusCode = context.Response.StatusCode;
                // Rewind the response body stream so we can read/copy it
                responseBody.Seek(0, System.IO.SeekOrigin.Begin);

                _logger.LogInformation($"[{correlationId}] Response: {statusCode} - {requestPath}");

                // Copy the contents of the temporary response stream back to the original stream
                await responseBody.CopyToAsync(originalBodyStream);

                // Restore the original response body stream on the context
                context.Response.Body = originalBodyStream;
            }
        }
    }
}
