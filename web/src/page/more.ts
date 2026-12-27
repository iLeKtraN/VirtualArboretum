import { api } from './api';
import { make, setText } from './html';
import { icon } from './icons';

/** Shared destinations, shown in a popover in the garden and inline elsewhere. */
export class More {
  readonly element: HTMLElement;
  private readonly label = make('span', {}, 'Notices');
  private readonly notices = make('a', { href: '#notices' }, icon('notices'), this.label);

  constructor(onSignedOut: () => void, onProblem: (error: unknown) => void, ...first: HTMLElement[]) {
    const signOut = async (): Promise<void> => {
      try {
        await api.signOut();
        onSignedOut();
      } catch (error) {
        onProblem(error);
      }
    };
    this.element = make('nav', { class: 'destinations', 'aria-label': 'More' }, this.notices, ...first,
      make('a', { href: '#herbarium' }, icon('herbarium'), 'Herbarium'), make('a', { href: '#seeds' }, icon('seeds'), 'Seed shelf'),
      make('a', { href: '#past' }, icon('past'), 'Past plants'), make('a', { href: '#place' }, icon('place'), 'Your place'),
      make('button', { type: 'button', class: 'quiet', onclick: () => void signOut() }, icon('exit'), 'Sign out'));
  }

  menu(): HTMLElement {
    this.element.popover = 'auto';
    this.element.id = 'garden-menu';
    const trigger = make('button', { type: 'button', class: 'menu-button', 'aria-label': 'More',
      popovertarget: this.element.id }, icon('menu'));
    this.element.addEventListener('click', (event) => {
      if (event.target instanceof Element && event.target.closest('a,button')) {
        this.element.hidePopover();
        trigger.focus({ preventScroll: true });
      }
    });
    return make('div', { class: 'menu' }, trigger, this.element);
  }

  async countUnread(): Promise<void> {
    try {
      const { unread } = await api.listNotices();
      setText(this.label, unread === 0 ? 'Notices' : `Notices (${unread} new)`);
      this.notices.toggleAttribute('data-has-new', unread > 0);
    } catch {
      // The count can wait a minute. If something is wrong, asking for the plants says so.
    }
  }
}

/** Where Open-Meteo's weather is shown, it is named. Nothing in the greenhouse. */
export const weatherCredits = (isReal: boolean): HTMLElement => (isReal
  ? make('p', { class: 'credits' }, 'Weather from ', make('a', { href: 'https://open-meteo.com/' }, 'Open-Meteo'), ' (CC BY 4.0).')
  : make('p', { class: 'credits' }, "Made up from the usual climate, because the real weather can't be reached."));
