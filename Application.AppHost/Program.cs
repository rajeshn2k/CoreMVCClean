var builder = DistributedApplication.CreateBuilder(args);

// ------------------------------------------------------------------
// Register the existing ASP.NET Core MVC application by path.
// AddDotnetProject does not require a ProjectReference in the AppHost
// (do not add one — it would compile the MVC app into the AppHost).
// Aspire injects OTLP environment variables into the MVC process
// automatically when it starts under AppHost orchestration.
// ------------------------------------------------------------------
// WithLaunchProfile is not available on DotnetProjectResource.
// Aspire selects the default launch profile from launchSettings.json automatically.
var mvcApp = builder.AddDotnetProject("core-mvc-clean", "../CoreMVCClean/Core.MVC.Clean.csproj");

builder.Build().Run();
