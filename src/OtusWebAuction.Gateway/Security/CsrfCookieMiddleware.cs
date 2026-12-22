namespace OtusWebAuction.Gateway.Security
{
    public sealed class CsrfCookieMiddleware(RequestDelegate next)
    {
        private static readonly HashSet<string> _unsafeMethods = new(StringComparer.OrdinalIgnoreCase)
            {
                HttpMethods.Post,
                HttpMethods.Put,
                HttpMethods.Patch,
                HttpMethods.Delete,
            };
        public async Task InvokeAsync(HttpContext context)
        {
            bool hasCookie = context.Request.Cookies.ContainsKey("access_token");
            bool hasHeader = context.Request.Headers.TryGetValue("X-Requested-With", out var value)
            && string.Equals(value, "fetch", StringComparison.Ordinal);
            if (_unsafeMethods.Contains(context.Request.Method) && hasCookie && !hasHeader)
            {
                context.Response.StatusCode = StatusCodes.Status400BadRequest;

                return;
            }

            await next(context);
        }
    }
}
