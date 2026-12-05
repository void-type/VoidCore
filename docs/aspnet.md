# VoidCore.AspNet

[![NuGet package](https://img.shields.io/nuget/v/VoidCore.AspNet.svg)](https://www.nuget.org/packages/VoidCore.AspNet/)

## Installation

```powerShell
dotnet add package VoidCore.AspNet
```

## Features

VoidCore.AspNet is an ASP.NET implementation of VoidCore.Model. It includes helpers for configuring a web application:

* Active Directory group authorization via Windows authentication, and role policies built from configuration (`AddAuthorizationPoliciesFromSettings`).
* Authorization by default: `AddFallbackAuthorizationPolicy` requires an authenticated user (or a named policy) for every endpoint that doesn't have its own `[Authorize]` or `[AllowAnonymous]`, including controllers, minimal APIs, health checks and the SPA fallback. Call `UseAuthentication()` and `UseAuthorization()` between `UseRouting()` and `UseSpaEndpoints()`. Authentication itself (Windows, cookies, OpenID Connect) is yours to register. Static files served by `UseStaticFiles()` are not endpoints and stay public. Role policies from configuration are optional, so an app that only needs a signed-in user can skip them.
* `AddApiAuthorizationStatusCodes` makes failed authorization under `/api` return 401 or 403 instead of the redirect to a sign-in page that cookie and OpenID Connect authentication send, which a SPA's fetch can't follow. It works with any authentication scheme.
* HTTPS with redirection and HSTS headers.
* Fluent CSP and X-Frame options header configuration.
* Antiforgery for SPAs. A rejected request returns a 400 `ProblemDetails` that says the security token is missing or invalid. ASP.NET Core only logs why at Information, so to see failures in production, set the log level of the `Microsoft.AspNetCore.Mvc.ViewFeatures.Filters` category to `Information` in your app's logging configuration (for Serilog, a `MinimumLevel:Override` entry). Callers that aren't a browser session, such as an API key or bearer token client, opt out per controller or action with `[IgnoreAntiforgeryToken]`.
* Exception handling (SPA and MVC) with logging.
  * API endpoint exceptions return a 500 `ProblemDetails` (`application/problem+json`) with a generic title and a trace id, using the framework's `IProblemDetailsService` (call `AddProblemDetails()`). In development the response describes the exception. Controllers need `[ApiController]` for this: derive them from `ApiControllerBase`. A controller without it returns an empty 500 body.
  * MVC will redirect to secure error or forbidden pages in non-development.
* Routing for SPA and Web API. Unmatched `/api` requests return a 404 `ProblemDetails` instead of the SPA, and so does any other empty API error response, such as a 401 or 403.
* `ApiControllerBase`, the base class for API controllers. It applies `[ApiController]` (inferred binding sources, a 400 `ValidationProblemDetails` for requests that can't be bound, and the 500 `ProblemDetails` above) and lists both problem responses for OpenAPI. Route controllers under `ApiRoutes.BasePath`, for example `[Route(ApiRoutes.BasePath + "/recipes")]`. Call `AddApiProblemDetails()` instead of `AddProblemDetails()` to also tidy the 400 text: it drops the repeated body parameter error and, outside development, replaces the JSON parser's messages, which name internal types, with generic ones. See [Upgrading](upgrades.md) for what else `[ApiController]` changes, such as `null` query values becoming 400s.
* A health check endpoint (`MapHealthEndpoint`) that returns 200 or 503 with each check's status in a JSON body. Register your checks with the framework's `AddHealthChecks().AddCheck(...)`. Pass `includeDetails` a function to also include each check's description and exception message for trusted callers: `HealthCheckDetails.AuthenticatedUsers` (signed-in users only), `HealthCheckDetails.Everyone` (an app without authentication), or your own. For anything beyond that, use `MapHealthChecks` with `HealthCheckEndpointExtensions.WriteResponseAsync` as the `ResponseWriter`.
* HttpResponder for converting Domain Event responses to IActionResult with appropriate status codes. A failed result is a 400 `ValidationProblemDetails` whose `errors` map each failure's UI handle to its messages, the same shape as a request that can't be bound.
