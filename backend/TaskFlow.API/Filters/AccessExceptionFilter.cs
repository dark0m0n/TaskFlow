using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace TaskFlow.API.Filters;

public class AccessExceptionFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        if (context.Exception is UnauthorizedAccessException)
        {
            context.Result = context.HttpContext.User.Identity?.IsAuthenticated == true
                ? new ForbidResult()
                : new UnauthorizedResult();
        }
        else if (context.Exception is KeyNotFoundException)
        {
            context.Result = new NotFoundResult();
        }
    }
}
