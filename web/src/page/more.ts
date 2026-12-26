import { api } from './api';
import { make, setText } from './html';

/** The links at the end of the garden's and the plant's page, with how many notices are new. */
export class More {
  readonly element: HTMLElement;
  private readonly notices = make('a', { href: '#notices' }, 'Notices');

  constructor(onSignedOut: () => void, onProblem: (error: unknown) => void, ...first: HTMLElement[]) {
    const signOut = async (): Promise<void> => {
      try {
        await api.signOut();
        onSignedOut();
      } catch (error) {
        onProblem(error);
      }
    };
    this.element = make('nav', { 'aria-label': 'More' }, this.notices, ...first,
      make('a', { href: '#herbarium' }, 'Herbarium'), make('a', { href: '#seeds' }, 'Seed shelf'), make('a', { href: '#past' }, 'Past plants'),
      make('a', { href: '#place' }, 'Your place'), make('button', { type: 'button', class: 'quiet', onclick: () => void signOut() }, 'Sign out'));
  }

  async countUnread(): Promise<void> {
    try {
      const { unread } = await api.listNotices();
      setText(this.notices, unread === 0 ? 'Notices' : `Notices (${unread} new)`);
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
