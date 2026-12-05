import { describe, expect, it } from "vitest";

import { formatDuration } from "@/shared/utils/duration.ts";

describe("formatDuration", () => {
  it("shows nothing for a link that has no duration", () => {
    expect(formatDuration(null)).toBe("—");
    expect(formatDuration(undefined)).toBe("—");
    expect(formatDuration(0)).toBe("—");
  });

  it("shows seconds with a tenth below a minute", () => {
    expect(formatDuration(12_400)).toBe("12,4 с");
    expect(formatDuration(900)).toBe("0,9 с");
  });

  it("switches to minutes at a minute and never leaves 60 seconds", () => {
    expect(formatDuration(59_960)).toBe("1 мин 0 с");
    expect(formatDuration(90_500)).toBe("1 мин 31 с");
    expect(formatDuration(600_000)).toBe("10 мин 0 с");
  });
});
