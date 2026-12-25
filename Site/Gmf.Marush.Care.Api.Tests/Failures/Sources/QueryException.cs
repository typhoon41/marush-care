using System.Data.Common;

namespace Gmf.Marush.Care.Api.Tests.Failures.Sources;

/// <summary>Stands in for SqlException, which has no public constructor.</summary>
public sealed class QueryException : DbException;
