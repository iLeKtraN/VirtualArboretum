type Attribute = string | number | boolean | ((event: Event) => void);

/** Makes an element. A function is a listener for the event after `on`. Text is always text, never markup. */
export function make<K extends keyof HTMLElementTagNameMap>(
  tag: K, attributes: Record<string, Attribute> = {}, ...children: (Node | string)[]
): HTMLElementTagNameMap[K] {
  const element = document.createElement(tag);
  for (const [name, value] of Object.entries(attributes)) {
    if (typeof value === 'function') {
      element.addEventListener(name.slice(2), value);
    } else if (value !== false) {
      element.setAttribute(name, value === true ? '' : String(value));
    }
  }
  element.append(...children);
  return element;
}

/** A part of the page that is on show. */
export interface View {
  readonly element: HTMLElement;
  /** Called when another view takes its place. */
  close?(): void;
}
