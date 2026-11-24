import { expect } from "@open-wc/testing";
import {
  cellToInputText,
  coerce,
  isEmptyCell,
  isMultiCellPaste,
  normalizeOption,
  parseClipboardTable,
  resize,
  summarizeMatrix,
  toInt,
  validateCell,
} from "../../../src/ProWorks.Umbraco.MatrixEditor/Client/src/utils.js";
import type { MatrixColumnConfig } from "../../../src/ProWorks.Umbraco.MatrixEditor/Client/src/types.js";

const col = (over: Partial<MatrixColumnConfig>): MatrixColumnConfig => ({ key: "c", label: "C", type: "text", ...over });

describe("resize", () => {
  it("pads and trims to the requested length", () => {
    expect(resize([1, 2, 3], 2, () => 0)).to.deep.equal([1, 2]);
    expect(resize([1], 3, () => 0)).to.deep.equal([1, 0, 0]);
    expect(resize(null, 2, () => "x")).to.deep.equal(["x", "x"]);
  });
});

describe("toInt", () => {
  it("parses numbers and numeric strings with a floor", () => {
    expect(toInt("5", 1)).to.equal(5);
    expect(toInt(-3, 1)).to.equal(0);
    expect(toInt(undefined, 2)).to.equal(2);
    expect(toInt("abc", 4, 1)).to.equal(4);
  });
});

describe("isEmptyCell", () => {
  it("treats null, blank text and unchecked as empty", () => {
    expect(isEmptyCell(null)).to.be.true;
    expect(isEmptyCell("  ")).to.be.true;
    expect(isEmptyCell(false)).to.be.true;
    expect(isEmptyCell(0)).to.be.false;
    expect(isEmptyCell("a")).to.be.false;
  });
});

describe("coerce", () => {
  it("parses numbers and currency, keeping bad input raw", () => {
    expect(coerce("currency", "$1,234.50")).to.equal(1234.5);
    expect(coerce("number", "-2")).to.equal(-2);
    expect(coerce("number", "")).to.equal(null);
    expect(coerce("number", "abc")).to.equal("abc");
  });

  it("reads spreadsheet-style booleans", () => {
    for (const yes of ["true", "Yes", "y", "1", "x", "✓", "on"]) expect(coerce("checkbox", yes)).to.be.true;
    expect(coerce("checkbox", "no")).to.be.false;
    expect(coerce("checkbox", "")).to.be.false;
  });

  it("normalizes dates to ISO", () => {
    expect(coerce("date", "2026-03-01")).to.equal("2026-03-01");
    expect(coerce("date", "March 1, 2026")).to.equal("2026-03-01");
    expect(coerce("date", "not a date")).to.equal("not a date");
  });

  it("matches dropdown options loosely", () => {
    const options = { options: ["Small", "300nmol", "5 μg"] };
    expect(coerce("dropdown", "small", options)).to.equal("Small");
    expect(coerce("dropdown", "300 NMOL", options)).to.equal("300nmol");
    expect(coerce("dropdown", "5 µg", options)).to.equal("5 μg");
    expect(coerce("dropdown", "Huge", options)).to.equal("Huge");
  });

  it("keeps text untrimmed", () => {
    expect(coerce("text", "  hi ")).to.equal("  hi ");
  });
});

describe("normalizeOption", () => {
  it("ignores case, spaces and look-alike characters", () => {
    expect(normalizeOption(" A b ")).to.equal("ab");
    expect(normalizeOption("µ")).to.equal(normalizeOption("μ"));
  });
});

describe("validateCell", () => {
  it("flags required empty cells, except checkboxes", () => {
    expect(validateCell(col({ required: true }), "")).to.equal("is required");
    expect(validateCell(col({ required: true, type: "checkbox" }), false)).to.equal(null);
    expect(validateCell(col({}), "")).to.equal(null);
  });

  it("checks each typed column", () => {
    expect(validateCell(col({ type: "number" }), "abc")).to.equal("must be a number");
    expect(validateCell(col({ type: "number" }), 3)).to.equal(null);
    expect(validateCell(col({ type: "date" }), "2026-02-30x")).to.equal("must be a valid date");
    expect(validateCell(col({ type: "date" }), "2026-02-03")).to.equal(null);
    expect(validateCell(col({ type: "dropdown", options: ["A"] }), "B")).to.equal("must be one of the listed options");
    expect(validateCell(col({ type: "link" }), "javascript:alert(1)")).to.contain("must be a URL");
    for (const ok of ["https://proworks.com", "/contact", "mailto:a@b.c", "tel:+15035550100", "#top"]) {
      expect(validateCell(col({ type: "link" }), ok)).to.equal(null);
    }
  });
});

describe("cellToInputText", () => {
  it("shows numbers and text, hides booleans and null", () => {
    expect(cellToInputText(12.5)).to.equal("12.5");
    expect(cellToInputText(true)).to.equal("");
    expect(cellToInputText(null)).to.equal("");
  });
});

describe("parseClipboardTable", () => {
  it("splits tabs and lines and drops the trailing newline", () => {
    expect(parseClipboardTable("a\tb\r\nc\td\r\n")).to.deep.equal([["a", "b"], ["c", "d"]]);
  });

  it("handles quoted cells with tabs, quotes and line breaks", () => {
    expect(parseClipboardTable('"x\ty"\t"say ""hi"""\n"line1\nline2"\tz')).to.deep.equal([
      ["x\ty", 'say "hi"'],
      ["line1\nline2", "z"],
    ]);
  });
});

describe("isMultiCellPaste", () => {
  it("detects tabs or extra lines but ignores one trailing newline", () => {
    expect(isMultiCellPaste("one")).to.be.false;
    expect(isMultiCellPaste("one\n")).to.be.false;
    expect(isMultiCellPaste("a\tb")).to.be.true;
    expect(isMultiCellPaste("a\nb")).to.be.true;
  });
});

describe("summarizeMatrix", () => {
  const value = {
    rows: [
      { cells: { a: "", b: null } },
      { label: "Lamp", cells: { a: "Small", b: 49, c: true } },
    ],
  };

  it("counts rows and previews the first non-empty row", () => {
    expect(summarizeMatrix(value)).to.equal("2 rows: Lamp, Small, 49, Yes");
  });

  it("prefers the caption", () => {
    expect(summarizeMatrix({ ...value, caption: "Prices" })).to.equal("Prices (2 rows)");
  });

  it("truncates and handles empty values", () => {
    expect(summarizeMatrix(value, 10)).to.equal("2 rows: L…");
    expect(summarizeMatrix(undefined)).to.equal("");
    expect(summarizeMatrix({ rows: [] })).to.equal("");
    expect(summarizeMatrix({ rows: [{ cells: {} }] })).to.equal("1 row");
  });
});
