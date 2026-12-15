
using System.Net.Http;

namespace Core.MVC.Clean
{
    public class CorrelationIdHandler : DelegatingHandler
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CorrelationIdHandler(
            IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var correlationId =
                _httpContextAccessor.HttpContext?
                    .Items["CorrelationId"]?.ToString();

            if (!string.IsNullOrWhiteSpace(correlationId))
            {
                request.Headers.Remove("X-Correlation-ID");

                request.Headers.TryAddWithoutValidation(
                    "X-Correlation-ID",
                    correlationId);
            }

            return base.SendAsync(request, cancellationToken);
        }
    }
}
