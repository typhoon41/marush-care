namespace Gmf.Marush.Care.Api.Tests.Calendar.Sources;

/// <summary>A new client the validator refuses, optionally sent together with a chosen client, the field it flags and its messages.</summary>
public sealed record NewClientRejectionData(string Reason, NewClientBody Client, bool WithChosenClient, string Field, IReadOnlyList<string> Messages)
{
    public override string ToString() => Reason;
}
