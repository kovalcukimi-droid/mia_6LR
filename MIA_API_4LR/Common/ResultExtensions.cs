using Microsoft.AspNetCore.Mvc;

namespace MIA_API_4LR.Common;

public static class ResultExtensions
{
    public static ActionResult ToActionResult<T>(
        this Result<T> result,
        Func<T, ActionResult>? onSuccess = null)
    {
        if (result.IsSuccess)
        {
            return onSuccess?.Invoke(result.Value!) ?? new OkObjectResult(result.Value);
        }

        var payload = new { message = result.Error };

        return result.ErrorType switch
        {
            ErrorType.Validation => new BadRequestObjectResult(payload),
            ErrorType.NotFound => new NotFoundObjectResult(payload),
            ErrorType.Conflict => new ConflictObjectResult(payload),
            ErrorType.Unauthorized => new UnauthorizedObjectResult(payload),
            _ => new ObjectResult(payload) { StatusCode = StatusCodes.Status500InternalServerError }
        };
    }
}
