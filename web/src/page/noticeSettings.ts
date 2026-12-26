import { api, RefusedError, SignedOutError, type Device, type NoticeOptions, type NoticeRule } from './api';
import { addDevice, deviceId, findObstacle, guessLabel, removeDevice } from './device';
import { make, moveTo, once, type View } from './html';
import { isTold, nothing, readChoices, writeRules, type Choices } from './noticeChoices';
import { formatDate } from './words';

const channelNames: Record<string, string> = { in_app: 'In the list on this page', web_push: 'On your devices' };

/** The rest of the page doesn't call it a sport. */
const kindNames: Record<string, string> = { sport_arose: 'Mutated branch' };

const obstacles = {
  not_secure: 'This page has to be opened at an https address before a device can get notices.',
  not_supported: "This browser can't get notices while the page is closed. On an iPhone or iPad, add the page to your home screen and open it from there.",
  blocked: 'Notices from this page are blocked here. Allow them in the browser\'s settings for this site, then open this page again.',
};

/** Which notices to get, and on which devices (SPEC §7.6). */
export function noticeSettingsView(
  options: NoticeOptions, rules: readonly NoticeRule[], push: { publicKey: string | null; devices: Device[] }, onSignedOut: () => void,
): View {
  const channels = options.channels.map((channel) => new ChannelChoices(options, channel.code, channelNames[channel.code] ?? channel.name, rules));
  const status = make('p', { role: 'status', class: 'status' });
  const save = make('button', { class: 'main-action' }, 'Save choices');
  const form = make('form', {
    class: 'choosing',
    onchange: () => status.replaceChildren(),
    onsubmit: (event) => {
      event.preventDefault();
      void attempt(status, save, onSignedOut, async () => {
        await api.saveNoticeRules(channels.flatMap((channel) => channel.write()));
        return 'Choices saved.';
      });
    },
  }, ...channels.map(({ element }) => element), save, status);

  return {
    element: make('main', { class: 'reading-page' },
      make('nav', { 'aria-label': 'Back' }, make('a', { href: '#notices' }, 'Back to the notices')),
      make('h1', {}, 'Choose your notices'),
      devicesPart(push.publicKey, push.devices, onSignedOut),
      form),
  };
}

function devicesPart(publicKey: string | null, first: Device[], onSignedOut: () => void): HTMLElement {
  const part = make('section', { class: 'devices' });
  const status = make('p', { role: 'status', class: 'status' });
  const content = make('div');
  const heading = make('h2', {}, 'Your devices');
  part.append(heading, content, status);

  const show = (devices: Device[]) => {
    const own = deviceId();
    const hasOwn = devices.some(({ id }) => id === own);
    const hadPlace = content.contains(document.activeElement);
    content.replaceChildren(
      make('ul', {}, ...devices.map((device) => {
        const name = device.label ?? 'A device without a name';
        const button: HTMLButtonElement = make('button', {
          type: 'button', class: 'quiet', 'aria-label': `Remove ${name}`,
          onclick: () => void attempt(status, button, onSignedOut, async () => {
            await removeDevice(device.id);
            show((await api.getPush()).devices);
            return `${name} gets no more notices.`;
          }),
        }, 'Remove');
        return make('li', {}, make('p', {}, make('strong', {}, name), `${device.id === own ? ', this device' : ''}. Added ${formatDate(new Date(device.addedAt))}.`), button);
      })),
      hasOwn ? '' : adding(show));
    if (hadPlace) {
      moveTo(heading); // the button that was used is gone
    }
  };

  const adding = (shown: (devices: Device[]) => void): HTMLElement => {
    const obstacle = findObstacle();
    if (publicKey === null) {
      return make('p', {}, "This arboretum isn't set up to send notices to devices yet.");
    }
    if (obstacle !== null) {
      return make('p', {}, obstacles[obstacle]);
    }
    const label = make('input', { id: 'device-label', maxlength: 100, autocomplete: 'off', value: guessLabel(navigator.userAgent) });
    const button = make('button', { class: 'main-action' }, 'Get notices on this device');
    return make('form', {
      onsubmit: (event) => {
        event.preventDefault();
        void attempt(status, button, onSignedOut, async () => {
          if (!(await addDevice(publicKey, label.value))) {
            return 'The browser was told not to allow notices, so nothing changed.';
          }
          shown((await api.getPush()).devices);
          return 'This device gets notices now, also while you are signed out.';
        });
      },
    }, make('label', { for: label.id }, 'What to call this device'), label, button);
  };

  show(first);
  return part;
}

/** Does something once, and says how it went. */
function attempt(status: HTMLElement, button: HTMLButtonElement, onSignedOut: () => void, work: () => Promise<string>): Promise<void> {
  return once(button, async () => {
    status.replaceChildren();
    status.removeAttribute('data-is-problem');
    try {
      status.textContent = await work();
    } catch (error) {
      if (error instanceof SignedOutError) {
        onSignedOut();
        return;
      }
      status.toggleAttribute('data-is-problem', true);
      status.textContent = error instanceof RefusedError ? error.message
        : error instanceof DOMException ? "The browser couldn't set this up. Check your connection and try again."
        : "Can't reach the arboretum, so nothing may have changed. Try again.";
      console.error(error);
    }
  });
}

/** One channel: a level, and exceptions by kind. */
class ChannelChoices {
  readonly element: HTMLElement;
  private readonly level = make('select');
  private readonly kinds = new Map<string, { select: HTMLSelectElement; following: HTMLOptionElement }>();

  constructor(private readonly options: NoticeOptions, private readonly channel: string, name: string, rules: readonly NoticeRule[]) {
    const choices = readChoices(options, rules, channel);
    this.level.id = `level-${channel}`;
    this.level.append(...options.levels.map(({ code, name: level }, place) => new Option(
      place === 0 ? 'Everything' : place === options.levels.length - 1 ? `${level} only` : `${level} and up`, code)), new Option('Nothing', nothing));
    this.level.value = choices.level;
    this.level.addEventListener('change', () => this.describe());

    const byKind = make('details', {}, make('summary', {}, 'Choose by kind'),
      // New seed is never told on a device (phase 2, R29).
      ...options.categories.filter(({ code }) => channel === 'in_app' || code !== 'seeds').map((category) => make('fieldset', {}, make('legend', {}, category.name),
        ...options.kinds.filter((kind) => kind.category === category.code).map((kind) => this.kindRow(kind.code, kindNames[kind.code] ?? kind.name, choices)))));
    byKind.open = choices.kinds.size > 0;
    this.element = make('fieldset', { class: 'channel' }, make('legend', {}, name),
      make('div', { class: 'choice' }, make('label', { for: this.level.id }, 'Tell me about'), this.level), byKind);
    this.describe();
  }

  write(): NoticeRule[] {
    const kinds: Choices['kinds'] = new Map();
    for (const [kind, { select }] of this.kinds) {
      if (select.value === 'always' || select.value === 'never') {
        kinds.set(kind, select.value);
      }
    }
    return writeRules(this.options, this.channel, { level: this.level.value, kinds });
  }

  private kindRow(kind: string, name: string, choices: Choices): HTMLElement {
    const following = new Option('', '');
    const select = make('select', { id: `kind-${this.channel}-${kind}` });
    select.append(following, new Option('Always', 'always'), new Option('Never', 'never'));
    select.value = choices.kinds.get(kind) ?? '';
    this.kinds.set(kind, { select, following });
    return make('div', { class: 'choice' }, make('label', { for: select.id }, name), select);
  }

  /** Says what following the level comes to. */
  private describe(): void {
    for (const [kind, { following }] of this.kinds) {
      following.text = `As above (${isTold(this.options, kind, this.level.value) ? 'yes' : 'no'})`;
    }
  }
}
