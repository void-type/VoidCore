# Upgrading

Notes for upgrading between versions of VoidCore: every major version, and minor versions that change behavior.

## Upgrading to 18.1

This release adds to VoidCore.Finance and needs no code changes.

### Added

* `InvestmentContributionModification` and a new `InvestmentRequest` constructor that takes them, to change the contribution for specific periods. `InvestmentRequest.ContributionModifications` lists them. See [Finance](finance.md).

### Changed

* `InvestmentCalculator` no longer lets a contribution below zero (a withdrawal) take the balance below zero. The withdrawal is limited to what the balance holds, and nothing is withdrawn from a balance that is already zero or less. This only changes results for a negative `periodicContribution` that used to drive the balance below zero. A negative `initialInvestment` still starts the balance below zero, and positive contributions are unchanged.
* `InvestmentResponse.TotalContributions` is the sum of what each period contributed, so it includes contribution changes and limited withdrawals.

### Fixed

* `AmortizationRequest` and `InvestmentRequest` deserialize with System.Text.Json. `AmortizationRequest` used to throw `InvalidOperationException` because its constructor took a different type of modification list than its property.

## Upgrading to 18.0

This is a major release with breaking changes. Recompile everything that depends on VoidCore, and work through "Do these first".

The biggest change is to the API conventions. VoidCore now builds on the framework's own pieces instead of custom ones: API controllers are expected to use `[ApiController]`, and errors that aren't domain failures use `ProblemDetails` (`application/problem+json`) instead of a custom `UserMessage`. Unhandled exceptions under `/api` are returned as a `ProblemDetails` 500 once `AddProblemDetails()` is registered, with one catch: a controller needs `[ApiController]` (derive from `ApiControllerBase`) for that. A controller without it returns a 500 with an empty body, and an exception outside a controller action is always a `ProblemDetails`. **Consumer frontends must handle a `ProblemDetails` response for 500s**, and should treat a 500 with no JSON body as a generic server error. Adopting `[ApiController]` adds the same shape for 400s that can't be bound. See "Recommended app changes" for the steps. The rest of the breaking changes are smaller and mostly came out of enabling stricter analyzers.

### Do these first

These break compilation or change behavior that an app and its clients depend on.

1. **Replace `services.AddApiExceptionFilter()` with `services.AddProblemDetails()`.** `UseSpaExceptionPage` now uses the framework's exception handler and throws at startup if `AddProblemDetails()` isn't registered. `services.AddApiProblemDetails()` registers it too and also tidies the 400 for requests that can't be bound (see "Recommended app changes").
2. **Update clients that read `message` from a 500 response.** An unhandled exception under `/api` is now a `application/problem+json` `ProblemDetails` (`status`, `title`, `type`, `traceId`), not a `UserMessage`. A controller needs `[ApiController]` for this, so derive your API controllers from `ApiControllerBase` (see "Recommended app changes"). A controller without it returns a 500 with an empty body: the framework's MVC problem details writer claims every controller endpoint but writes nothing without `[ApiController]`. Show the `title` and include the `traceId` so a user can report it, and show a generic message when there is no JSON body.
3. **Change `ApiRouteAttribute.BasePath` to `ApiRoutes.BasePath`** (and `ApiRouteAttribute.IsApiRequest` to `ApiRoutes.IsApiRequest`). `ApiRouteAttribute` is removed.
4. **`MapHealthEndpoint()` no longer returns each check's description and exception message.** Monitors that read `description` or `error` from the JSON body stop seeing them. See the health endpoint note below to turn them back on, for example for authenticated users only.

### Changed

* `EventPipelineAbstract.InnerHandler` is now a protected property instead of a protected field. Subclasses that assign it compile unchanged, but they must be recompiled.
* `RequestLoggerAbstract.Logger` is now a protected property instead of a protected readonly field. Subclasses must be recompiled.
* `AuditableRepositoryDecorator`, `SoftDeletableRepositoryDecorator`, `EventHandlerDecorator`, `EntityMessage<TId>`, `RuleValidatorInternal`, `WorkflowOptionsBuilder`, `ProgrammaticWorkflowOptionsBuilder` and `GetWebClientInfo.WebClientInfo` are now sealed. They already had internal constructors, so apps couldn't create or inherit them. Public classes with public or protected constructors stay unsealed so they can be customized.
* `ValueObject` now defines the `<`, `<=`, `>` and `>=` operators. A null value sorts before any non-null value.
* `ValueObject.CompareTo(null)` now returns 1 as `IComparable` requires. Previously it threw a `NullReferenceException`.
* `ValueObject` only treats a type as a proxy of its base type when it is in the `Castle.Proxies` namespace (EF Core lazy-loading proxies). Previously any type whose name ended in `Proxy` was also unwrapped (a NHibernate convention), so two unrelated `...Proxy` types could compare as equal.
* `AddServicesFromAssemblies` and `AddServicesFromAssembliesAsBaseType` now throw `NotSupportedException` instead of `NotImplementedException` for an unsupported `ServiceLifetime`.
* `VoidCore.Model` and `VoidCore.EntityFramework` now use `ConfigureAwait(false)` consistently. Code that depended on resuming on a captured synchronization context after calling these libraries must marshal back to it explicitly. `VoidCore.AspNet` is unaffected because ASP.NET Core has no synchronization context.
* `PaginationOptions` now corrects out-of-range input instead of passing it to the query: `Page` is at least 1 and `Take` is at least 0 (a `Take` of 0 still queries an empty page). Previously a page of 0 or a huge page could produce a negative or overflowed offset. There is no upper limit on `Take`, so validate it if it comes from untrusted input. The new public `PaginationOptions.Skip` gives the overflow-safe offset.
* `EfReadOnlyRepository.Count` now counts all entities matching the specification and ignores its pagination. Previously a paged specification returned the size of the page.
* `ApplyEfSpecification` (and so every EF repository query) throws `InvalidOperationException` if a specification enables pagination without an ordering, because unordered pages can repeat or skip rows. Add an ordering that ends with a unique property. Counting is unaffected. The `ToItemSet` extension on `IQueryable<T>` (VoidCore.EntityFramework) has the same rule: it throws when paging is enabled and the query has no `OrderBy`, `OrderByDescending`, `ThenBy`, `ThenByDescending`, `Order` or `OrderDescending` in its chain (an ordering inside a lambda, like a sorted subquery in a projection, doesn't count). Queries with paging disabled are unaffected.
* Saving a modified entity that implements `IAuditable` no longer overwrites `CreatedOn` and `CreatedBy`. Previously updating a detached entity (for example `Update` with an object mapped from a DTO) replaced them with the DTO's default values.
* `SplitDateRangeIntoIntervals` now validates its arguments immediately: it throws `ArgumentOutOfRangeException` for an interval of less than 1 day (previously 0 days looped forever and negative values misbehaved) and for an undefined `OverlapMitigation` (previously only thrown once enumerated). It no longer throws near `DateTime.MaxValue`.
* `DateTimeRange.StartDate` and `EndDate` are get-only instead of `init`. `with` expressions and object initializers that set them no longer compile, because they could produce a range that starts after it ends.
* Security headers (`UseXFrameOptions`, `UseReferrerPolicy`, the Cross-Origin headers, `UseContentSecurityPolicy` and the rest) now replace an existing header instead of appending. Previously a response re-executed by `UseStatusCodePagesWithReExecute` (every non-API 404 or 403 page in `UseSpaExceptionPage`) got duplicated values such as `X-Frame-Options: DENY, DENY`, which browsers can ignore.
* `UseReportingEndpoints` takes an `IReadOnlyDictionary<string, string>` (name to one absolute or relative URL) instead of `Dictionary<string, List<string>>`. The old header quoted the names and repeated them for multiple URLs, which isn't valid, so browsers dropped it. Names and URLs are validated at startup. A URL must be percent-encoded, and browsers only send reports to https endpoints.
* `UseSpaEndpoints` no longer sends unmatched requests under `/api` to the SPA fallback. They get a 404 `ProblemDetails` (written by `UseSpaExceptionPage`, which also gives any other empty API error response, such as a 401 or 403 from authorization, a `ProblemDetails` body), including a request with the wrong method for an existing route (not a 405). Previously `GET /api/typo` returned the SPA HTML with a 200 and `POST /api/typo` a 400 antiforgery failure. Requests such as `/apiary` still fall back to the SPA.
* `AddSettingsSingleton` no longer binds non-public setters, so a settings property with `private set` or `protected set` stays at its default. Use `init` or `set`. The old behavior only existed to bind properties with a private setter, from before `init` was available. Properties with `init` bind as before. Get-only scalar properties have never been bound, while get-only collections and objects that are already initialized are still filled in.
* **Removed** `AddGlobalAuthorizeFilter(policy)`. It was an MVC filter, so it only covered controllers and ran after routing and model binding. Use `AddFallbackAuthorizationPolicy(policy)`, which covers every endpoint through the authorization middleware, and add `UseAuthentication()` and `UseAuthorization()` between `UseRouting()` and `UseSpaEndpoints()`. Without a policy name it requires any authenticated user. Mark endpoints that must stay public, like a health check for an uptime monitor, with `[AllowAnonymous]`. The dev-only anonymous filter from `AddWindowsAuthentication` doesn't bypass the fallback policy.
* **Removed** `ApiRouteAttribute` (`[ApiRoute("x")]`). Nothing used it except for the constant. Use `[Route(ApiRoutes.BasePath + "/x")]`, or just `[Route("api/x")]` with the prefix matching `ApiRoutes.BasePath`. The `BasePath` constant and `IsApiRequest(HttpContext)` moved to the new static class `ApiRoutes` in the same namespace, so `ApiRouteAttribute.BasePath` becomes `ApiRoutes.BasePath`.
* **Removed** `ApiRouteExceptionFilterAttribute` and `AddApiExceptionFilter()`. `UseSpaExceptionPage` now handles API exceptions with the framework's exception handler and `IProblemDetailsService`, so it also covers exceptions outside of controller actions. Replace the `AddApiExceptionFilter()` call with `AddProblemDetails()`, which `UseSpaExceptionPage` requires. An unhandled exception under `/api` returns a 500 `ProblemDetails` (`application/problem+json`: `status`, `title`, `type` and a `traceId`) instead of a `UserMessage`. In development the response also describes the exception (`title` is the exception type, `detail` its message, and an `exception` extension has the full details). That is the developer exception page, so a request that accepts `text/html` gets the HTML page. The exception is logged at Error by the framework. To change the response, use the standard options, for example `AddProblemDetails(options => options.CustomizeProblemDetails = context => ...)`. Update clients that read `message` from a 500 response (see "Recommended app changes" below).
* **Breaking:** `HttpResponder` returns a failed result (`Respond`, `RespondWithFile` and `RespondWithInlineFile`) as a 400 `ValidationProblemDetails` (`application/problem+json`) instead of `{ items: [{ message, uiHandle, code }] }`. `errors` maps each failure's `uiHandle` (the name of the field in error) to its messages, so the response has the same shape as the 400 for a request that can't be bound and an app has one error format. A failure without a `uiHandle` is under the empty key (`""`). A failure's `code`, if any, is in the `codes` extension. `title` and `traceId` come from the framework. Update clients that read `items` (see "Recommended app changes" below), and remove `[ProducesResponseType(typeof(IItemSet<IFailure>), 400)]` from actions: `ApiControllerBase` already lists the `ValidationProblemDetails` 400.
* **Breaking:** the keys of `errors` in the 400 for a request that can't be bound are the names the client sends: the `$.` prefix of a JSON path is dropped (`$.startTime` is `startTime`, `$[0].id` is `[0].id`) and the body itself is the empty key (it was `$`). A member name from model validation is converted with the app's JSON naming policy, camelCase by default (`Name` is `name`, `Items[0].Quantity` is `items[0].quantity`), and kept as it is when the policy is null. Names in a JSON path are never converted, so a `[JsonPropertyName]` is respected there. A validation error on a member is keyed by the member's C# name (`FullName`), which the naming policy converts (`fullName`), so it doesn't see a `[JsonPropertyName("full_name")]` on that member. Likewise a dictionary key that is validated through a member path is converted like any other name. The messages from the framework's validators still use the property's name as declared ("The Name field is required."). `AddApiProblemDetails()` does this, so an app doesn't map names. Failures from `HttpResponder` already use the handles you gave them, which are not changed.
* A request that fails antiforgery validation gets a 400 `ProblemDetails` with a `title` of "The security token for this request is missing or invalid." and a `detail` that names the header and the cookie, instead of a generic "Bad Request" that looks like any other bad request. This is part of `AddSpaSecurityServices`. A caller that isn't a browser session (an API key or bearer token) has no token to send: mark its controller or action with `[IgnoreAntiforgeryToken]`, which the automatic validation respects.
* `HttpResponder.Respond(IResult)` now returns an empty 200 on success as documented. It was returning 204 because ASP.NET turns a null `ObjectResult` into No Content. A null success value in `Respond<T>` still returns 204.
* **Breaking:** `MapHealthEndpoint` no longer includes each check's description and exception message in the JSON body by default, because they can expose server and database details to anyone who can reach the endpoint. `WriteResponseAsync(context, report)` hides them by default as well, so the two are consistent. To include them, pass a function to `includeDetails` that decides per request, for example `MapHealthEndpoint(includeDetails: HealthCheckDetails.AuthenticatedUsers)` to show details to signed-in users only (`HealthCheckDetails.Everyone` for an app without authentication, or your own function). `WriteResponseAsync(context, report, includeDetails)` takes a `bool` for the same choice when you map the endpoint yourself with `MapHealthChecks`. Requiring authorization on the endpoint still works through the returned builder (`.RequireAuthorization()`).
* `TextHelpers.Link` HTML-encodes the caption and URL. If you passed HTML as the caption, it is now shown as text. It doesn't check the URL, so validate a URL that comes from user input before you link to it (a `javascript:` URL runs script when clicked).
* `GetSafeFileName` now also replaces `:` and other characters that are only invalid on Windows, so a name is the same on every platform, repeated `..` left behind by a replacement, and trailing dots and spaces. Names Windows reserves for devices (`CON`, `NUL`, `COM1`, with or without an extension) are prefixed with the replacement, and an empty result becomes the replacement (or `_` when the replacement is blank or only dots and spaces, so the result is never blank or a dot name). It never throws for the text you give it: a replacement that contains invalid characters or `..` has them removed instead. Use it on the file name only. `GetSafeFilePath` is not a sandbox: it leaves rooted paths intact, so check the path starts with your expected folder.
* `GetTypeNameWithoutEnding` never strips a name to an empty string. For example `Settings` with the ending `settings` stays `Settings`.
* `AutoPolicyAuthorizeAttribute` only removes a trailing `Only` (after an optional `Attribute` suffix) from the class name, so `ReadOnlyUser` is the policy `ReadOnlyUser` instead of `Read`, `UserOnlyAttribute` is still `User`, and a class named just `Only` throws instead of silently using the default policy. Classes that already end in `Only` are unaffected.
* `Email`, `EmailOptionsBuilder.SetSubject` and `AddRecipient` throw `ArgumentException` for a subject or recipient containing a line break (header injection) and for a blank recipient. `Email` copies its recipients.
* `HttpResponder.RespondWithInlineFile` only shows images (except SVG), audio, video, PDF, and plain text inline. Other types, such as HTML and SVG, are sent as downloads so a user-supplied file can't run script on your site. `RespondWithFile` sends `application/octet-stream` instead of the non-standard `application/force-download`.
* `AmortizationCalculator` handles a payment smaller than the interest due (for example a missed payment through `AmortizationPaymentModification`) as a real loan does: only what was paid counts as interest, the unpaid interest is added to the balance, and the new `AmortizationPeriod.InterestCapitalized` reports it. Previously the interest was charged but never added to the balance and `TotalPaid` counted it as paid (a loan with one missed payment reported a total paid about 90 more than the sum of the payments). `InterestPayment` is now interest actually paid, `TotalInterestPaid` and `TotalPaid` are totals of cash actually paid, and a schedule with underpayments can end with a balance left. The last payment of a loan now closes out the sub-cent rounding residue of the payment calculation, so `BalanceLeft` ends at exactly 0.
* `Financial` functions, `AmortizationRequest` and `InvestmentRequest` throw `ArgumentOutOfRangeException` for a rate of -100% or less, and for a rate and number of periods whose growth can't be represented, instead of a `DivideByZeroException` or `OverflowException`. `Payment` with a rate too small to matter no longer divides by zero. `NumberOfPeriods` throws `ArgumentException` when the payment can never pay off the balance. If you catch `OverflowException` or `DivideByZeroException` around these calls, also catch `ArgumentOutOfRangeException`, or validate the rate (greater than -100%) before building the request.
* `Financial.InterestPayment` and `PrincipalPayment` for the first period of an annuity due (`paymentDueAtBeginningOfPeriod`) now return 0 interest, as Excel and VB do. Previously they returned a negative interest.
* `AddServicesFromAssembliesAsBaseType` registers closed implementations of an open generic base type (such as `IHandler<,>`) against their closed form (`IHandler<A, B>`). Previously it registered them against the open type, which made the service provider throw when it was built. Open generic implementations are only registered against open generic base types, and are skipped for a non-generic base type, which previously threw as well.
* `EventHandlerSyncAbstract.Handle` reports an exception thrown by `HandleSync` through the returned task like an async handler, instead of throwing before the caller can await.
* The `Combine` and `CombineAsync` extensions on `IEnumerable<IResult>` and `IEnumerable<Task<IResult>>` pass the sequence to `Result.Combine` and `Result.CombineAsync` instead of copying it to an array first. The sequence is still enumerated once. For `CombineAsync`, an exception from a null sequence or from enumerating it is now reported through the returned task instead of being thrown when you call it.
* `Slugify` transliterates letters that have no accent to remove (`ß`, `æ`, `ø`, `ł`, and similar) instead of dropping them, trims leading and trailing hyphens, cuts a single word longer than the maximum length instead of returning an empty slug, and throws `ArgumentOutOfRangeException` for a negative maximum length.
* `PrintObject` throws for a null object immediately, skips indexers, and formats values with the invariant culture.

### Added

* `ApiControllerBase` in `VoidCore.AspNet.Routing`, the base class for API controllers. It applies `[ApiController]` and lists the `ValidationProblemDetails` 400 and `ProblemDetails` 500 responses for OpenAPI. See "Recommended app changes".
* `TaskHelpers.WhenAllAggregate` in `VoidCore.Model.Threading`. It waits for many tasks like `Task.WhenAll`, but when tasks fail it throws an `AggregateException` with every failure, where `await Task.WhenAll(...)` only rethrows the first. It has generic and non-generic versions, takes the tasks inline or as any array or sequence (`params IEnumerable`), and returns `T[]`.
* `AddApiProblemDetails` in `VoidCore.AspNet.Routing`. It registers `AddProblemDetails()` and tidies the 400 `ValidationProblemDetails` for a request that can't be bound: it drops the repeated body parameter error and, outside development, replaces the JSON parser's messages (which name internal types) with generic ones. See "Recommended app changes".
* `HealthCheckDetails` in `VoidCore.AspNet.Health`, ready-made policies for the `includeDetails` parameter of `MapHealthEndpoint`: `AuthenticatedUsers` and `Everyone`.
* `CreateRuleForEach` on `RuleValidatorAbstract` and the validator builder in `VoidCore.Model.RuleValidator`. It checks each item of a collection and fails once for every item in error, so a UI can mark every item instead of only the first. See [Model](model.md).

### Dependency versions

VoidCore declares the minimum Microsoft package versions it needs (10.0.0 for `Microsoft.Extensions.*` and EF Core) instead of the latest patch, so it doesn't force your app's package versions up. NuGet resolves the lowest version that satisfies every reference, so an app that only gets these packages through VoidCore ends up on 10.0.0. Reference current patch versions directly in your app, and keep NuGet Audit enabled, so security fixes reach your app.

### Recommended app changes: use the framework's API conventions

VoidCore's API conventions predate `[ApiController]`, and 18.0 moves them onto it. Handling `ProblemDetails` for 500s is required (see "Do these first"). The rest of these changes are optional, but they remove custom code and give clients a standard error shape. They are verified against ASP.NET Core 10 in the VoidCore tests, but haven't been rolled out to an app yet. Try them on one app first.

**What `[ApiController]` changes**

| Request | Without `[ApiController]` | With `[ApiController]` |
|---|---|---|
| `?page=abc` for an `int` | The action runs with `page = 0` and an invalid `ModelState` | 400 `ValidationProblemDetails` naming `page` |
| JSON body with a wrong type or `null` for a non-nullable property, or malformed or empty JSON | The action runs with a `null` body model, which usually fails with a `NullReferenceException` and a vague 500 | 400 `ValidationProblemDetails` with the field path and reason |
| A non-nullable string property is `null` in the body | The action runs with an invalid `ModelState` | 400 |
| An error status with no body, like `NotFound()` | Empty body | `ProblemDetails` body |
| A missing `int` (query or body) | `0`, no error | `0`, no error. Use `required` or `int?` with a domain rule. |

Domain failures follow the same shape. `HttpResponder` returns a failed result as a 400 `ValidationProblemDetails` (see "Breaking" above), so there is one 400 shape for the client to handle.

**Steps**

1. Replace `services.AddApiExceptionFilter()` with `services.AddApiProblemDetails()`, or with the framework's `services.AddProblemDetails()` if you want the framework's default 400 text. `AddApiProblemDetails()` calls `AddProblemDetails()` (it takes the same optional configuration) and tidies the 400 `ValidationProblemDetails` for a request that can't be bound: an unreadable body no longer also reports that the body parameter (for example `request`) is required, and outside development the JSON parser's messages for `$` keys (which name internal types and positions) become "The value is not valid." or "The request body is not valid." The keys are the names the client sends (see "Breaking" above). It also sets `SuppressConsumesConstraintForFormFileParameters`, so uploads that aren't `multipart/form-data` reach the action (see "Things that catch apps out"); set it back with `PostConfigure<ApiBehaviorOptions>` after this call to keep the framework's 415. Keep `services.AddControllers()`. Keep calling `UseSpaExceptionPage(env)` before routing: it now handles API exceptions.
2. Derive the API controllers from `ApiControllerBase`. It applies `[ApiController]` and lists the `ValidationProblemDetails` 400 and `ProblemDetails` 500 responses for OpenAPI, so a new controller can't forget either. You can also add `[ApiController]` to your own base class, but a controller without it returns an empty 500 body. Keep routing the controllers under the shared prefix with `[Route(ApiRoutes.BasePath + "/recipes")]`: `[ApiController]` requires attribute routing and doesn't add the `/api` prefix. Controllers and `UseSpaExceptionPage`/`UseSpaEndpoints` must agree on the prefix, which is why `ApiRoutes.BasePath` (and `ApiRoutes.IsApiRequest`) stay in VoidCore.
3. Remove `[FromBody]`, `[FromQuery]`, `[FromRoute]` and `[FromServices]` where the inferred source is what you want: complex types come from the body, registered services are injected, simple types come from the route or query string. Keep an attribute for anything else, for example a complex type from the query string.
4. Update the client's API error handling to accept two response shapes (plus the empty-body cases):
   * A 400 `application/problem+json` with `errors` (a map of field name to a list of messages). It is returned for a domain failure from `HttpResponder` (the field name is the failure's `uiHandle`, or the empty key when it has none) and for a binding or validation problem (the field name is the JSON property name, for example `id`, or the empty key for the body itself). Show the messages next to the matching inputs when the names line up, and the rest as general messages. Always show `title` when there is no `errors`. A domain failure that has `code`s lists them in a `codes` extension.
   * An unhandled exception: 500 `application/problem+json` with a generic `title` and a `traceId`. Show the `title`, and include the `traceId` so a user can report it. Don't read `message` from a 500 anymore. A controller without `[ApiController]` returns an empty body, so also show a generic message when there is no JSON body.
   * Other errors (404, 401, 403) are `ProblemDetails` with a `title`. A request that failed antiforgery validation is a 400 with no `errors` and a `title` that says the security token is missing or invalid.
5. Decide whether to keep the default 400 for binding errors, or turn it off with `ConfigureApiBehaviorOptions(o => o.SuppressModelStateInvalidFilter = true)` and validate in your handlers. We recommend keeping it: without it, a bad body arrives as a `null` model.
6. `ApiControllerBase` already lists the `ValidationProblemDetails` 400 and `ProblemDetails` 500 results for OpenAPI. An action's own `[ProducesResponseType]` for the same status code replaces the base's for that action, so don't declare a 400 yourself: a domain failure is the same `ValidationProblemDetails`.

**Things that catch apps out**

These come from `[ApiController]` and the framework, not from VoidCore. Check your app and its client for each.

* **A `null` query value becomes a 400.** Before, `?isActive=null` for a `bool?` or `int?` parameter set an invalid `ModelState` that nothing read, and the parameter was null. Now it is a 400 naming the parameter. This is common in generated API clients, which only omit `undefined` and send `null` as the text `null`, so a list page that always sends its filters can fail with a message like "The value 'null' is not valid." Omit null values from the query. The same goes for any other value that was invalid but ignored.
* **An array of simple types is inferred as the body.** `int[] ids` on a GET is bound from the body under `[ApiController]`, so keep `[FromQuery]` on array parameters. Simple types like `int`, `bool` and `string` are inferred from the query or route.
* **A file upload only matches `multipart/form-data`.** An `IFormFile` parameter is inferred as a form file and the action gets a `multipart/form-data` consumes constraint. In a plain ASP.NET Core app a request with another content type gets a 415 and one with no content type still reaches the action. With `UseSpaEndpoints()` both would get a 404 and the action would never run: the SPA fallback endpoint has no content type constraint, so the framework skips the 415, and requests without a content type only consider endpoints without a constraint. `AddApiProblemDetails()` sets `SuppressConsumesConstraintForFormFileParameters` so those requests reach your action and it can report the missing file itself. If you only call `AddProblemDetails()`, set it yourself with `services.AddControllers().ConfigureApiBehaviorOptions(options => options.SuppressConsumesConstraintForFormFileParameters = true)`. Binding is unchanged: a simple parameter posted next to the file still needs `[FromForm]`, because simple types are inferred from the query or route.
* **Non-nullable reference properties are required.** With nullable reference types enabled, a request record's `string Name` or `List<T> Items` is implicitly required: `null` or a missing property is a 400, while an empty string is accepted and reaches your validator. Declare a property nullable when your own validator should report it. Value types like `int` default to `0` with no error, so use `int?` when you need to tell missing from zero.
* **A controller without `[ApiController]` returns an empty 500 body** for an unhandled exception. Derive from `ApiControllerBase`.
* **The error text.** The `request` entry and the parser's messages described in step 1 are in the framework's default response. `AddApiProblemDetails()` tidies them.
* **Generated clients.** Documenting the problem responses changes a generated client's error type to `ProblemDetails` (or a union with it). Code that annotates a response as `HttpResponse<T, IItemSetOfIFailure>` needs the new type or `unknown`.
* **A 404 or other error with no body becomes a `ProblemDetails`** body, both from your controllers (`[ApiController]`) and for a request that matches no route or is refused by authorization (`UseSpaExceptionPage`). Check clients that expect an empty body.

**Result:** the wire has one error shape for 400: `ValidationProblemDetails`, for domain failures and for requests that can't be bound alike. A client reads `errors` and `title` whatever the cause.

## Upgrading to 17.0

Audit and soft-delete timestamps are now always **UTC `DateTimeOffset`** values, and time is supplied by .NET's built-in `TimeProvider`. There is one convention and one set of types.

### Removed

* `IDateTimeService`, `NowDateTimeService`, `UtcNowDateTimeService`, `DiscreteDateTimeService`. Use `TimeProvider` instead.
* `IAuditableWithOffset` and `ISoftDeletableWithOffset`. `IAuditable` and `ISoftDeletable` now use `DateTimeOffset`.
* `AddAuditabilityWithOffset` and `AddSoftDeletabilityWithOffset`. Use `AddAuditability` and `AddSoftDeletability`.
* The `DateTime` overloads of `SetAuditCreated`, `SetAuditModified`, and `SetSoftDeleted`.

### Changed

* `AddAuditability`, `AddSoftDeletability`, and `SetAuditableProperties` take a `TimeProvider` instead of an `IDateTimeService`.
* `IAuditable.CreatedOn`/`ModifiedOn` and `ISoftDeletable.DeletedOn` are `DateTimeOffset` (`DeletedOn` is nullable).
* `SetAuditableProperties` previously passed a `DateTime` to entities implementing `IAuditableWithOffset`. It now sets the correct UTC value.
* `ICurrentUserAccessor` has a new synchronous `string GetUserName()`. Custom implementations must add it. It should return the same name as `GetUser().Login` without evaluating policies.

### Added

* `AuditableSaveChangesInterceptor` and `SoftDeletableSaveChangesInterceptor` in `VoidCore.EntityFramework` set audit and soft-delete properties for both `SaveChanges` and `SaveChangesAsync`. They replace overriding `SaveChanges` in your DbContext. See [Entity Framework](entityFramework.md).
* `ApplySoftDeleteQueryFilter()` hides soft-deleted entities from queries. `IncludeSoftDeleted()` and `OnlySoftDeleted()` bypass that filter, for example for a recycle bin.
* `SoftDeletableSaveChangesInterceptor.RequireRecycleBin` makes soft-deleting before permanently deleting mandatory.
* `MapHealthEndpoint()` in `VoidCore.AspNet` maps a `/health` endpoint that returns 200 or 503 with each check's description and exception message in a JSON body. See [ASP.NET](aspnet.md).

### Steps

1. Register a `TimeProvider` in dependency injection.

   ```csharp
   services.AddSingleton(TimeProvider.System);
   ```

2. Replace `IDateTimeService` constructor parameters and fields with `TimeProvider`. `Moment` and `MomentWithOffset` become `GetUtcNow()` (which returns a UTC `DateTimeOffset`).
3. In tests, replace `DiscreteDateTimeService` with `FakeTimeProvider` from the `Microsoft.Extensions.TimeProvider.Testing` package.

   ```csharp
   var timeProvider = new FakeTimeProvider(new DateTimeOffset(2001, 2, 12, 0, 0, 0, TimeSpan.Zero));
   ```

4. Change entity properties from `DateTime` to `DateTimeOffset` (and `DateTime?` to `DateTimeOffset?`). Replace `IAuditableWithOffset`/`ISoftDeletableWithOffset` with `IAuditable`/`ISoftDeletable`.
5. Replace calls to `AddAuditabilityWithOffset` and `AddSoftDeletabilityWithOffset` with `AddAuditability` and `AddSoftDeletability`.
6. Add an EF migration to convert existing `datetime`/`datetime2` columns to `datetimeoffset`. Remove any `HasColumnType("datetime")` mappings on those properties. Existing values that were stored as local time must be converted to UTC during the migration or they will be misread. Values already stored as UTC can be converted directly.

   ```sql
   -- Only if values were stored as local time (adjust the time zone name): convert them to UTC first.
   UPDATE dbo.Recipe SET CreatedOn = CreatedOn AT TIME ZONE 'Central Standard Time' AT TIME ZONE 'UTC';

   -- Then convert the column. Existing values are treated as UTC (+00:00).
   ALTER TABLE dbo.Recipe ALTER COLUMN CreatedOn datetimeoffset NOT NULL;
   ```

   Repeat for each audit and soft-delete column.

7. Add `GetUserName()` to any custom `ICurrentUserAccessor` implementation.
8. If your DbContext overrides `SaveChanges` and `SaveChangesAsync` to call `SetAuditableProperties`, remove the overrides and the `TimeProvider` and `ICurrentUserAccessor` constructor parameters. Register the interceptors instead. The interceptors are singletons, so `ICurrentUserAccessor` and `TimeProvider` must be singletons too.

   ```csharp
   services.AddSingleton<AuditableSaveChangesInterceptor>();
   services.AddSingleton<SoftDeletableSaveChangesInterceptor>(); // Only if you use ISoftDeletable.

   services.AddDbContext<MyDbContext>((provider, options) => options
       .UseSqlServer(connectionString)
       .AddInterceptors(
           provider.GetRequiredService<AuditableSaveChangesInterceptor>(),
           provider.GetRequiredService<SoftDeletableSaveChangesInterceptor>()));
   ```

   The `AddAuditability` and `AddSoftDeletability` repository decorators still work for non-EF repositories but shouldn't be combined with the interceptors.
