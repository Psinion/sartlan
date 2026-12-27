import { describe, expect, it } from "vitest";
import { glossaryEntryToLine, glossaryToJson, glossaryToText, parseGlossary } from "./glossary.ts";

describe("parseGlossary", () => {
  it("reads the lines a person pastes", () => {
    const { entries, unparsable } = parseGlossary("сигма = сигма\nСтранник = Странник | Скиталец");

    expect(unparsable).toEqual([]);
    expect(entries).toEqual([
      { term: "сигма", renderings: ["сигма"], approved: true },
      { term: "Странник", renderings: ["Странник", "Скиталец"], approved: true }
    ]);
  });

  it("collects the lines that are not terms", () => {
    const { entries, unparsable } = parseGlossary("без разделителя\nтермин = вариант\n= вариант\nтермин =");

    expect(entries).toEqual([{ term: "термин", renderings: ["вариант"], approved: true }]);
    expect(unparsable).toEqual(["без разделителя", "= вариант", "термин ="]);
  });

  it("merges a term written twice", () => {
    const { entries } = parseGlossary("странник = скиталец\nСтранник = странник | бродяга");

    expect(entries).toHaveLength(1);
    expect(entries[0].renderings).toEqual(["скиталец", "странник", "бродяга"]);
  });

  it("reads a JSON column the app wrote", () => {
    const stored = "[{\"term\":\"сигма\",\"renderings\":[\"сигма\",\"сигм-волна\"],\"approved\":false}]";

    expect(parseGlossary(stored).entries).toEqual([
      { term: "сигма", renderings: ["сигма", "сигм-волна"], approved: false }
    ]);
  });

  it("reads a column that stopped being JSON as nothing", () => {
    expect(parseGlossary("[{\"term\": \"сигма\"")).toEqual({ entries: [], unparsable: [] });
    expect(parseGlossary(null)).toEqual({ entries: [], unparsable: [] });
  });

  it("reads the note a person writes after the renderings", () => {
    const { entries, unparsable } = parseGlossary("Странник = Странник | Скиталец # он, не склоняется");

    expect(unparsable).toEqual([]);
    expect(entries[0].renderings).toEqual(["Странник", "Скиталец"]);
    expect(entries[0].note).toBe("он, не склоняется");
  });

  it("leaves an entry without a note without one", () => {
    expect(parseGlossary("Странник = Странник").entries[0].note).toBeUndefined();
    expect(parseGlossary("Странник = Странник #").entries[0].note).toBeUndefined();
  });

  it("keeps the first note when a term is written twice", () => {
    const { entries } = parseGlossary("странник = скиталец # он\nстранник = бродяга # она");

    expect(entries).toHaveLength(1);
    expect(entries[0].renderings).toEqual(["скиталец", "бродяга"]);
    expect(entries[0].note).toBe("он");
  });

  it("keeps a note the app wrote as JSON", () => {
    const stored = "[{\"term\":\"Странник\",\"renderings\":[\"Странник\"],\"note\":\"он, мужского рода\"}]";

    expect(parseGlossary(stored).entries[0].note).toBe("он, мужского рода");
  });
});

describe("glossaryToJson", () => {
  it("writes what reading accepts", () => {
    const { entries } = parseGlossary("странник = скиталец | бродяга");

    expect(JSON.parse(glossaryToJson(entries))).toEqual([
      { term: "странник", renderings: ["скиталец", "бродяга"], approved: true }
    ]);
  });

  it("keeps an empty glossary an empty column", () => {
    expect(glossaryToJson([])).toBe("");
  });

  it("writes the note only when there is one", () => {
    const { entries } = parseGlossary("странник = скиталец # он\nсигма = сигма");

    expect(JSON.parse(glossaryToJson(entries))).toEqual([
      { term: "странник", renderings: ["скиталец"], approved: true, note: "он" },
      { term: "сигма", renderings: ["сигма"], approved: true }
    ]);
  });
});

describe("glossaryToText", () => {
  it("unfolds a JSON column into lines", () => {
    const stored = "[{\"term\":\"странник\",\"renderings\":[\"скиталец\",\"бродяга\"],\"approved\":true}]";

    expect(glossaryToText(stored)).toBe("странник = скиталец | бродяга");
  });

  it("shows pasted lines as they are", () => {
    expect(glossaryToText("странник = скиталец\nбез разделителя")).toBe("странник = скиталец\nбез разделителя");
  });

  it("keeps an unconfirmed proposal out of the lines a person agreed to", () => {
    const stored = "[{\"term\":\"странник\",\"renderings\":[\"скиталец\"],\"approved\":true},"
      + "{\"term\":\"сигма\",\"renderings\":[\"сигма\"],\"approved\":false}]";

    expect(glossaryToText(stored)).toBe("странник = скиталец");
  });

  it("shows a note on the same line as its term", () => {
    const stored = "[{\"term\":\"странник\",\"renderings\":[\"скиталец\",\"бродяга\"],\"note\":\"он, не склоняется\"}]";

    expect(glossaryToText(stored)).toBe("странник = скиталец | бродяга # он, не склоняется");
  });

  it("keeps a line a person wrote as it was written", () => {
    expect(glossaryToText("странник = скиталец # он")).toBe("странник = скиталец # он");
  });
});

describe("glossaryEntryToLine", () => {
  it("renders one entry as the line a person edits it in", () => {
    expect(glossaryEntryToLine({ term: "Странник", renderings: ["Странник", "Скиталец"], approved: false }))
      .toBe("Странник = Странник | Скиталец");
  });

  it("keeps the note a scan earned on that same line", () => {
    expect(glossaryEntryToLine({ term: "Ксенослут", renderings: ["Ксенослут"], approved: false, note: "он, не склоняется" }))
      .toBe("Ксенослут = Ксенослут # он, не склоняется");
  });

  it("drops a duplicate rendering before writing the line", () => {
    expect(glossaryEntryToLine({ term: "сигма", renderings: ["сигма", "Сигма"], approved: true }))
      .toBe("сигма = сигма");
  });
});

describe("the Reference Language form of a term", () => {
  it("reads the form riding behind the term", () => {
    const { entries, unparsable } = parseGlossary("Gein @凯恩 = Гейн | Кэйн");

    expect(unparsable).toEqual([]);
    expect(entries[0].term).toBe("Gein");
    expect(entries[0].referenceForm).toBe("凯恩");
    expect(entries[0].renderings).toEqual(["Гейн", "Кэйн"]);
  });

  it("carries the form through JSON and back", () => {
    const { entries } = parseGlossary("Gein @凯恩 = Гейн # он, не склоняется");
    const stored = glossaryToJson(entries);
    const again = parseGlossary(stored);

    expect(stored).toContain("\"referenceForm\":\"凯恩\"");
    expect(again.entries[0].referenceForm).toBe("凯恩");
    expect(again.entries[0].note).toBe("он, не склоняется");
  });

  it("shows the form on the line a person edits", () => {
    const stored = "[{\"term\":\"Gein\",\"renderings\":[\"Гейн\"],\"referenceForm\":\"凯恩\"}]";

    expect(glossaryToText(stored)).toBe("Gein @凯恩 = Гейн");
    expect(glossaryEntryToLine({ term: "Gein", renderings: ["Гейн"], referenceForm: "凯恩" }))
      .toBe("Gein @凯恩 = Гейн");
  });

  it("keeps the first form when a term is written twice", () => {
    const { entries } = parseGlossary("Gein @凯恩 = Гейн\nGein @基恩 = Гейн | Кэйн");

    expect(entries).toHaveLength(1);
    expect(entries[0].referenceForm).toBe("凯恩");
    expect(entries[0].renderings).toEqual(["Гейн", "Кэйн"]);
  });
});
