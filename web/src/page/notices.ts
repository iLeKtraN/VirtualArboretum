import { api, RefusedError, SignedOutError, type Notice, type NoticeList } from './api';
import { make, type View } from './html';
import { back } from './past';
import { formatDate, formatTime } from './words';

/** The list of notices (SPEC §7.6). Opening it marks what it shows as read. */
export function noticesView({ unread, notices }: NoticeList, onSignedOut: () => void): View {
  const status = make('p', { class: 'problem', role: 'alert' });
  const empty = make('p', { hidden: notices.length > 0, tabindex: -1 }, 'No notices. When your plant needs you or does something new, it is said here.');
  const list = make('ul', { class: 'notices' });

  const dismiss = async (notice: Notice, line: HTMLElement, button: HTMLButtonElement) => {
    button.disabled = true;
    status.textContent = '';
    try {
      await api.dismiss(notice.id);
      // The keyboard's place moves on to the next notice.
      const next = (line.nextElementSibling ?? line.previousElementSibling)?.querySelector('button');
      line.remove();
      empty.hidden = list.childElementCount > 0;
      (next ?? empty).focus();
    } catch (error) {
      button.disabled = false;
      if (error instanceof SignedOutError) {
        onSignedOut();
      } else {
        status.textContent = error instanceof RefusedError ? error.message : "Can't reach the arboretum, so it wasn't dismissed. Try again.";
      }
    }
  };

  list.append(...notices.map((notice) => {
    const at = new Date(notice.occurredAt);
    const button = make('button', { type: 'button', class: 'quiet', 'aria-label': `Dismiss: ${notice.title}`, onclick: () => void dismiss(notice, line, button) }, 'Dismiss');
    const line: HTMLElement = make('li', { 'data-level': notice.level },
      make('h2', {}, notice.title, notice.isRead ? '' : make('span', { class: 'new' }, 'New')),
      make('p', {}, notice.body),
      make('footer', {}, make('time', { datetime: notice.occurredAt }, `${formatDate(at)}, ${formatTime(at)}`), button));
    return line;
  }));

  const newest = notices[0];
  if (unread > 0 && newest !== undefined) {
    api.markRead(newest.id).catch(() => undefined); // they stay new until the list is opened again
  }

  return {
    element: make('main', { class: 'reading-page' }, back(), make('h1', {}, 'Notices'), status, empty, list,
      make('nav', { 'aria-label': 'More' }, make('a', { href: '#notice-settings' }, 'Choose your notices'))),
  };
}
