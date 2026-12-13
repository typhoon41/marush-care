namespace Gmf.Marush.Care.Api.Models;

/// <summary>The signed token of an owner's decision link.</summary>
public record DecisionRequest
{
    public const int MaximumTokenLength = 200;

    public string Token { get; set; } = string.Empty;
}
