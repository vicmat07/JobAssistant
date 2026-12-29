using JobAssistant.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace JobAssistant.API.Common;

[ApiController]
[Route("api/[controller]")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public abstract class ApiControllerBase : ControllerBase
{
    protected ActionResult ToProblem(Error error) => error.Type switch
    {
        ErrorType.NotFound => Problem(error.Message, statusCode: StatusCodes.Status404NotFound),
        ErrorType.Conflict => Problem(error.Message, statusCode: StatusCodes.Status409Conflict),
        ErrorType.Validation => BadRequest(new ValidationProblemDetails(error.Details)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = error.Message
        }),
        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, null)
    };
}
