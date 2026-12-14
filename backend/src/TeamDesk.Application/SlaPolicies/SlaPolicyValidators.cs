using FluentValidation;

namespace TeamDesk.Application.SlaPolicies;

public class UpdateSlaPolicyRequestValidator : AbstractValidator<UpdateSlaPolicyRequest>
{
    private const int MaxMinutes = 30 * 24 * 60; // 30 days

    public UpdateSlaPolicyRequestValidator()
    {
        RuleFor(x => x.FirstResponseMinutes).InclusiveBetween(1, MaxMinutes);
        RuleFor(x => x.ResolutionMinutes).InclusiveBetween(1, MaxMinutes)
            .GreaterThanOrEqualTo(x => x.FirstResponseMinutes)
            .WithMessage("Resolution time cannot be shorter than the first response time.");
    }
}
