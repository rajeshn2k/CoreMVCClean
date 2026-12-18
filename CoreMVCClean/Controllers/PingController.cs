using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Core.MVC.Clean.Controllers
{
    public class PingController : Controller
    {
        private readonly IConfiguration configuration;

        private readonly ILogger<PingController> _logger;

        public PingController(IConfiguration configuration, ILogger<PingController> logger)
        {
            this.configuration = configuration;
            _logger = logger;
        }

        public IActionResult Index()
        {
            var runtimeInfo = new Dictionary<string, string>
            {
                ["ProcessName"] = Process.GetCurrentProcess().ProcessName,
                ["HostTime"] = DateTime.Now.ToString(),
                ["ASPNETCORE_ENVIRONMENT"] =
                    Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                ["Book API Url"] = configuration["bookAPIUrl"],
                ["Person API Url"] = configuration["personAPIUrl"]
            };

            _logger.LogDebug("Runtime Environment: {@RuntimeInfo}", runtimeInfo);

            return View(runtimeInfo);
        }
    }
}