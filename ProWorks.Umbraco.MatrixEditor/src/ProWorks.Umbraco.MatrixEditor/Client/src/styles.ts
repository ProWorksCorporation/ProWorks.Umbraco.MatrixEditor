import { css } from "@umbraco-cms/backoffice/external/lit";

/**
 * Native form controls styled to match the Umbraco UI library.
 * Native inputs are used (rather than uui-input) so we can align text, read the caret position
 * for keyboard navigation and handle multi-cell paste directly.
 */
export const matrixInputStyles = css`
  input:not([type="checkbox"]),
  select,
  textarea {
    box-sizing: border-box;
    width: 100%;
    min-height: var(--uui-size-11, 33px);
    padding: var(--uui-size-1, 3px) var(--uui-size-space-3, 9px);
    font: inherit;
    font-size: var(--uui-type-small-size, 14px);
    color: var(--uui-color-text);
    background: var(--uui-color-surface);
    border: 1px solid var(--uui-color-border);
    border-radius: var(--uui-border-radius, 3px);
    outline: none;
  }
  textarea {
    resize: vertical;
    min-height: calc(var(--uui-size-11, 33px) * 1.6);
    line-height: 1.4;
  }
  input:not([type="checkbox"]):hover,
  select:hover,
  textarea:hover {
    border-color: var(--uui-color-border-emphasis);
  }
  input:focus-visible,
  select:focus-visible,
  textarea:focus-visible {
    border-color: var(--uui-color-focus);
    outline: 2px solid var(--uui-color-focus);
    outline-offset: -1px;
  }
  input[readonly],
  textarea[readonly],
  select:disabled {
    background: var(--uui-color-disabled);
    color: var(--uui-color-disabled-contrast);
  }
  input[type="checkbox"] {
    width: 18px;
    height: 18px;
    margin: 0;
    accent-color: var(--uui-color-selected);
  }
  input[type="checkbox"]:focus-visible {
    outline: 2px solid var(--uui-color-focus);
    outline-offset: 2px;
  }
`;
