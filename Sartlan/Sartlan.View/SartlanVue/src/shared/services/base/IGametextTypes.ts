// A hand edit over one game line. The Source Text of an entry is never edited by hand — it is the
// game's text and Export matches on it.
export interface ITextEntryUpdateRequest {
  // The Translation as it stands in the editor; an empty string clears the line.
  translation: string;
  // null leaves the Speaker alone.
  speaker: string | null;
  // null leaves the Review state alone; true dismisses the Verdict, false returns the entry to Review.
  reviewed: boolean | null;
}
