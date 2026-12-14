using FluentValidation;

namespace TeamDesk.Dtos;

public class SaveTeamRequestValidator : AbstractValidator<SaveTeamRequest>
{
    public SaveTeamRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(500);
    }
}
