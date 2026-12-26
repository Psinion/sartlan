using Sartlan.Application.Data;
using Sartlan.Application.OperationResults;

namespace Sartlan.Application.Validation;

// The ceiling the Translationese Watchlist refuses to grow past. It belongs in the Application,
// not in a form: the same number answers adding and switching back on, and a check never sees a
// longer list than this.
public static class TranslationeseWatchlist
{
    public const int MaxEntries = 100;

    // The language translations are written in today; a Watchlist entry whose Language differs is
    // stored and shown but never read against a Translation.
    public const string TargetLanguage = "ru";
}
