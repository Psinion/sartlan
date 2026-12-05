import { describe, expect, it } from "vitest";
import { glossaryToJson, glossaryToText, parseGlossary } from "./glossary.ts";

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
});
