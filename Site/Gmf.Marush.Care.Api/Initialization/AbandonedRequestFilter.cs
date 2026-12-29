using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Gmf.Marush.Care.Api.Initialization;

/// <summary>
/// Ends a request whose client is gone with 499, so the work it stopped is not emailed to the developer as a failure.
/// </summary>
internal sealed class AbandonedRequestFilter : IExceptionFilter
{
    public void OnException(ExceptionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        // SqlClient reports a cancelled query as a database error, not as a cancellation.
        if (!context.HttpContext.RequestAborted.IsCancellationRequested
            || context.Exception is not (OperationCanceledException or DbException))
        {
            return;
        }

        context.Result = new StatusCodeResult(StatusCodes.Status499ClientClosedRequest);
        context.ExceptionHandled = true;
    }
}
