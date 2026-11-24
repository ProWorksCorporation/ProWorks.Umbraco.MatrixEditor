import { expect, fixture, html } from "@open-wc/testing";
import { BehaviorSubject } from "@umbraco-cms/backoffice/external/rxjs";
import "../../../src/ProWorks.Umbraco.MatrixEditor/Client/src/value-summary.element.js";

type SummaryElement = HTMLElement & { api: unknown; updateComplete: Promise<unknown> };

async function render(value: unknown) {
  const el = await fixture<SummaryElement>(html`<proworks-matrix-editor-value-summary></proworks-matrix-editor-value-summary>`);
  el.api = { value: new BehaviorSubject(value).asObservable(), destroy() {} };
  await el.updateComplete;
  return el;
}

describe("proworks-matrix-editor-value-summary", () => {
  it("renders the summary with a title", async () => {
    const el = await render({ caption: "Price list", rows: [{ cells: { a: "x" } }] });
    const span = el.shadowRoot!.querySelector("span")!;
    expect(span.textContent).to.equal("Price list (1 row)");
    expect(span.getAttribute("title")).to.equal("Price list (1 row)");
  });

  it("renders nothing for an empty value", async () => {
    const el = await render(undefined);
    expect(el.shadowRoot!.querySelector("span")).to.equal(null);
  });
});
