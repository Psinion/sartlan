using Sartlan.Application.Data.Repositories;
using Sartlan.Application.Data.Repositories.Translationese;
using Sartlan.Application.DTOs.Translationese;
using Sartlan.Application.Mappings.Translationese;
using Sartlan.Application.Modules.Translationese.Commands;
using Sartlan.Application.Modules.Translationese.Commands.Handlers;
using Sartlan.Application.OperationResults;
using Sartlan.Application.Validation;

namespace Sartlan.Data.EF.Access.Handlers.Translationese.Commands;

public class UpdateTranslationeseEntryHandler : IUpdateTranslationeseEntryHandler
{
    private readonly IUnitOfWork unitOfWork;
    private readonly ITranslationeseRepository translationeseRepository;

    public UpdateTranslationeseEntryHandler(
        IUnitOfWork unitOfWork,
        ITranslationeseRepository translationeseRepository)
    {
        this.unitOfWork = unitOfWork;
        this.translationeseRepository = translationeseRepository;
    }

    public async Task<OperationResult<TranslationeseEntryDto>> Handle(
        UpdateTranslationeseEntryCommand request,
        CancellationToken cancellationToken = default)
    {
        var entry = await translationeseRepository.GetByIdAsync(request.Id, cancellationToken);

        if (entry is null)
        {
            return OperationError.NotFound();
        }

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

        // Switching a dead construction back on pays into the same ceiling as adding one.
        if (request.IsEnabled && !entry.IsEnabled
            && await translationeseRepository.CountEnabledAsync(cancellationToken) >= TranslationeseWatchlist.MaxEntries)
        {
            return OperationError.Failure(
                "watchlist_full",
                $"Реестр на {TranslationeseWatchlist.MaxEntries} конструкций — выключите или удалите то, что не срабатывает");
        }

        entry.Pattern = pattern;
        entry.Kind = request.Kind;
        entry.Note = note;
        entry.Language = language;
        entry.IsEnabled = request.IsEnabled;
        entry.UpdatedAt = DateTime.UtcNow;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return entry.ToDto();
    }
}
