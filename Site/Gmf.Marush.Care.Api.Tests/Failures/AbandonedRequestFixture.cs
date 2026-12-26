using Gmf.Marush.Care.Api.Initialization;
using Gmf.Marush.Care.Api.Tests.Failures.Sources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using ActionContext = Microsoft.AspNetCore.Mvc.ActionContext;

namespace Gmf.Marush.Care.Api.Tests.Failures;

/// <summary>Which failures end quietly because the client is gone, and which still reach the developer.</summary>
public sealed class AbandonedRequestFixture
{
    [TestCaseSource(typeof(AbandonedRequestSource), nameof(AbandonedRequestSource.Cases))]
    public void EndOnlyAbandonedWork(AbandonedRequestData failure)
    {
        var context = Failed(failure);

        new AbandonedRequestFilter().OnException(context);

        StatusOf(context).ShouldEqual(failure.ExpectedStatus);
    }

    private static int? StatusOf(ExceptionContext context) => (context.Result as IStatusCodeActionResult)?.StatusCode;

    private static ExceptionContext Failed(AbandonedRequestData failure)
    {
        var request = new DefaultHttpContext { RequestAborted = new CancellationToken(failure.ClientIsGone) };
        return new ExceptionContext(new ActionContext(request, new RouteData(), new ActionDescriptor()), [])
        {
            Exception = failure.Exception
        };
    }
}
