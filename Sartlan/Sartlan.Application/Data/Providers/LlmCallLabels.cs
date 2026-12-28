namespace Sartlan.Application.Data.Providers;

// The purpose a model request carries into the call journal: a hundred identical message blobs
// without a reason written on them are unreadable. The TS mirror of these codes lives in
// SartlanVue/src/shared/utils/llmLogLabels.ts and gives each its Russian name.
public static class LlmCallLabels
{
    // A call nobody labelled — still journaled, still visible.
    public const string Unlabeled = "completion";

    public const string GametextBatch = "gametext_batch";
    public const string GametextRepair = "gametext_repair";
    public const string GametextRecheck = "gametext_recheck";

    public const string ChainLink = "chain_link";
    public const string ChainRepair = "chain_repair";
    public const string ChainEditing = "chain_editing";

    public const string Rewrite = "rewrite";
    public const string GlossaryScan = "glossary_scan";
    public const string GlossaryRender = "glossary_render";
    public const string Synopsis = "synopsis";
}
