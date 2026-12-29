using System.Data.Common;
using Microsoft.AspNetCore.Http;

namespace Gmf.Marush.Care.Api.Tests.Failures.Sources;

/// <summary>A fake DbException stands in for SqlException, which has no public constructor.</summary>
public static class AbandonedRequestSource
{
    public static IEnumerable<TestCaseData> Cases =>
    [
        Row(new AbandonedRequestData(Failure: "cancelled work, client gone", new OperationCanceledException(),
            ClientIsGone: true, ExpectedStatus: StatusCodes.Status499ClientClosedRequest)),
        Row(new AbandonedRequestData(Failure: "database error, client gone", A.Fake<DbException>(),
            ClientIsGone: true, ExpectedStatus: StatusCodes.Status499ClientClosedRequest)),
        Row(new AbandonedRequestData(Failure: "defect, client gone", new InvalidOperationException(),
            ClientIsGone: true, ExpectedStatus: null)),
        Row(new AbandonedRequestData(Failure: "cancelled work, client waiting", new OperationCanceledException(),
            ClientIsGone: false, ExpectedStatus: null)),
        Row(new AbandonedRequestData(Failure: "database error, client waiting", A.Fake<DbException>(),
            ClientIsGone: false, ExpectedStatus: null))
    ];

    private static TestCaseData Row(AbandonedRequestData data) => new TestCaseData(data).SetArgDisplayNames(data.Failure);
}
