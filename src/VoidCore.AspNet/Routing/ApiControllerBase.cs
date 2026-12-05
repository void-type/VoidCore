using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace VoidCore.AspNet.Routing;

/// <summary>
/// The base class for API controllers. Derive every controller under <see cref="ApiRoutes.BasePath"/> from it, for example
/// <c>[Route(ApiRoutes.BasePath + "/recipes")] public class RecipesController : ApiControllerBase</c>.
/// <para>
/// It applies <see cref="ApiControllerAttribute"/>, which infers parameter binding sources and returns a 400
/// <see cref="ValidationProblemDetails"/> for a request that can't be bound. It also makes an unhandled exception in an action a
/// 500 <see cref="ProblemDetails"/> with <c>application/problem+json</c> (see <see cref="RoutingApplicationBuilderExtensions.UseSpaExceptionPage"/>).
/// A controller without <see cref="ApiControllerAttribute"/> returns an empty 500 body instead, so a controller that forgets the
/// base class loses it. The base class lists both problem responses for OpenAPI. An action that declares its own 400 or 500
/// response type replaces the listed one.
/// </para>
/// </summary>
[ApiController]
[ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest, "application/problem+json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError, "application/problem+json")]
public abstract class ApiControllerBase : ControllerBase
{
}
