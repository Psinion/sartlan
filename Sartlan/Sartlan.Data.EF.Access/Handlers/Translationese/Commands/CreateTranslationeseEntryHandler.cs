using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Translationese.Commands;
using Sartlan.Application.Modules.Translationese.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;
using Sartlan.Domain.Entities.Translationese;

namespace Sartlan.Data.EF.Access.Handlers.Translationese.Commands;

// Adds a construction to the app-wide Translationese Watchlist. Every refusal here is what keeps
// the list a list of constructions: a pattern that cannot compile never reaches the check, the
// ceiling refuses the drift into a phrase collection, and a repeated phrase cannot be added twice
// under different words.
public class CreateTranslationeseEntryHandler : ICreateTranslationeseEntryHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly ITranslationeseRepository translationeseRepository;

    public CreateTranslationeseEntryHandler(
        IUnitOfWork unitOfWork,
        ITranslationeseRepository translationeseRepository)
    {
        this.unitOfWork = unitOfWork;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<TranslationeseEntryDto>> Handle(
        CreateTranslationeseEntryCommand request,
        CancellationToken cancellationToken = default)
    {
        var pattern = request.Pattern.Trim();
        var note = request.Note.Trim();
        var language = string.IsNullOrWhiteSpace(request.Language)
            ? TranslationeseWatchlist.TargetLanguage
            : request.Language.Trim().ToLowerInvariant();

        if (pattern.Length == 0 || note.Length == 0)
        {
            return OperationError.Failure("empty_field", "Нужны и оборот, и что с ним делать");
        }

        if (language.Length == 0 || language.Length > 8)
        {
            return OperationError.Failure("bad_language", "Язык — короткое обозначение, например «ru»");
        }

        if (WatchedConstruction.TryCompile(request.Kind, pattern) is null)
        {
            return OperationError.Failure("bad_pattern", "Такой оборот нельзя прочитать — проверьте шаблон");
        }

        // The list is at most MaxEntries long, so the duplicate check reads it rather than
        // teaching the repository another query for a number this small.
        var duplicate = (await translationeseRepository.GetAllAsync(cancellationToken))
            .Any(entry => entry.Pattern == pattern);

        if (duplicate)
        {
            return OperationError.Failure("duplicate_pattern", "Такой оборот уже в реестре");
        }

        if (await translationeseRepository.CountEnabledAsync(cancellationToken) >= TranslationeseWatchlist.MaxEntries)
        {
            return OperationError.Failure(
                "watchlist_full",
                $"Реестр на {TranslationeseWatchlist.MaxEntries} конструкций — выключите или удалите то, что не срабатывает");
        }

        var entry = await translationeseRepository.CreateAsync(
            new TranslationeseEntry
            {
                Pattern = pattern,
                Kind = request.Kind,
                Note = note,
                Language = language,
                IsEnabled = true,
                CreatedAt = DateTime.UtcNow
            },
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.ToDto();
    }
}
