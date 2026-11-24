import { expect } from "@open-wc/testing";
import { api as MatrixUfmFilter } from "../../../src/ProWorks.Umbraco.MatrixEditor/Client/src/matrix.ufm-filter.js";

describe("matrix UFM filter", () => {
  const filter = new MatrixUfmFilter();
  const value = { rows: [{ cells: { a: "Arc desk lamp", b: 49 } }] };

  it("summarizes a matrix value for block labels", () => {
    expect(filter.filter(value)).to.equal("1 row: Arc desk lamp, 49");
  });

  it("accepts a max length argument", () => {
    expect(filter.filter(value, "8")).to.equal("1 row:…");
  });

  it("passes through empty and plain values", () => {
    expect(filter.filter(null)).to.equal(null);
    expect(filter.filter(undefined)).to.equal(undefined);
    expect(filter.filter("text")).to.equal("text");
  });
});
