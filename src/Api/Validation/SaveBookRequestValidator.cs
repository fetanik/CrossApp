using Api.Contracts;
using FluentValidation;

namespace Api.Validation;

public sealed class SaveBookRequestValidator : AbstractValidator<SaveBookRequest>
{
    public SaveBookRequestValidator()
    {
        RuleFor(request => request.Id)
            .Must(id => id is null || (id.Length > 0 && id.Trim() == id && id.Length <= BookLimits.IdMaxLength))
            .WithMessage(
                $"Ідентифікатор не може бути порожнім чи містити пробіли і має бути не довшим за {BookLimits.IdMaxLength} символів.");

        RuleFor(request => request.Isbn)
            .NotEmpty()
            .WithMessage("ISBN не може бути порожнім.")
            .MaximumLength(BookLimits.IsbnMaxLength)
            .WithMessage($"ISBN не довший за {BookLimits.IsbnMaxLength} символів.");

        RuleFor(request => request.Title)
            .NotEmpty()
            .WithMessage("Назва книги не може бути порожньою.")
            .MaximumLength(BookLimits.TitleMaxLength)
            .WithMessage($"Назва не довша за {BookLimits.TitleMaxLength} символів.");

        RuleFor(request => request.Author)
            .NotEmpty()
            .WithMessage("Автор не може бути порожнім.")
            .MaximumLength(BookLimits.AuthorMaxLength)
            .WithMessage($"Ім'я автора не довше за {BookLimits.AuthorMaxLength} символів.");

        RuleFor(request => request.Year)
            .InclusiveBetween(BookLimits.MinYear, BookLimits.MaxYear)
            .WithMessage(
                $"Рік видання має бути від {BookLimits.MinYear} до {BookLimits.MaxYear}.");

        RuleFor(request => request.Copies)
            .Must(copies => copies is null || copies == BookLimits.CopiesPerRequest)
            .WithMessage(
                "Один запит описує один фізичний примірник, тому copies має дорівнювати 1.");
    }
}
