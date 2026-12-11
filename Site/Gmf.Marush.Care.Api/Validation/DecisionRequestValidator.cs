using FluentValidation;
using Gmf.Marush.Care.Api.Models;

namespace Gmf.Marush.Care.Api.Validation;

public class DecisionRequestValidator : AbstractValidator<DecisionRequest>
{
    public DecisionRequestValidator() =>
        RuleFor(x => x.Token)
            .NotEmpty().WithMessage("Link odluke nije potpun.")
            .MaximumLength(DecisionRequest.MaximumTokenLength).WithMessage("Link odluke nije ispravan.");
}
