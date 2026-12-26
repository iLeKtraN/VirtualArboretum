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

/** Puts the keyboard's place, and so a screen reader's, on something that isn't a control. */
export function moveTo(element: HTMLElement): void {
  element.tabIndex = -1;
  element.focus({ preventScroll: true });
}

/** Does something once at a time. The button is only marked as off, because disabling it would lose the keyboard's place. */
export async function once(button: HTMLButtonElement, work: () => Promise<void>): Promise<void> {
  if (button.ariaDisabled === 'true') {
    return;
  }
  button.ariaDisabled = 'true';
  try {
    await work();
  } finally {
    button.ariaDisabled = null;
  }
}

/** Leaves the same words alone, so that a screen reader doesn't read them out again. */
export function setText(element: HTMLElement, text: string): void {
  if (element.textContent !== text) {
    element.textContent = text;
  }
}

/** Goes to another view, or loads the same one again. It then says what has just happened. */
export function go(hash: string, message = ''): void {
  arrival = message;
  if (hash === location.hash) {
    dispatchEvent(new HashChangeEvent('hashchange'));
  } else {
    location.hash = hash;
  }
}

let arrival = '';

/** What there is to say on arrival, once. */
export function takeArrival(): string {
  const message = arrival;
  arrival = '';
  return message;
}

/** Names the browser's tab after what is on show. */
export function setTitle(heading: string): void {
  document.title = heading === 'Arboretum' ? heading : `${heading} - Arboretum`;
}

/** A part of the page that is on show. */
export interface View {
  readonly element: HTMLElement;
  /** Whether it is night in what it shows. Then the page is dark. */
  readonly isDark?: boolean;
  /** Called when another view takes its place. */
  close?(): void;
}
