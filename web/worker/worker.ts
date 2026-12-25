/**
 * Runs in the browser when the page is closed, and shows the notices the server pushes (SPEC §7.6). It keeps nothing for
 * use without a connection. It is built to /worker.js, because a worker only looks after pages next to or below it.
 */
declare const self: ServiceWorkerGlobalScope;

/** `PushContent` in the API. */
interface PushContent {
  id: string;
  title: string;
  body: string;
  occurredAt: string;
}

// `timestamp` and `badge` work in Chrome but are missing from TypeScript's own list.
type Options = NotificationOptions & { timestamp?: number; badge?: string };

self.addEventListener('install', () => void self.skipWaiting());

self.addEventListener('push', (event) => {
  const content = read(event.data);
  // A browser takes the permission back from a page that gets a message and shows nothing, so there is always something.
  const options: Options = content === null
    ? { body: 'There is news. Open the arboretum to see it.', icon: '/icon-192.png', badge: '/badge-96.png' }
    : { body: content.body, tag: content.id, timestamp: Date.parse(content.occurredAt), icon: '/icon-192.png', badge: '/badge-96.png' };
  event.waitUntil(self.registration.showNotification(content?.title ?? 'Arboretum', options));
});

self.addEventListener('notificationclick', (event) => {
  event.notification.close();
  event.waitUntil(openPlant());
});

function read(data: PushMessageData | null): PushContent | null {
  try {
    const content = data?.json() as Partial<PushContent> | undefined;
    return typeof content?.title === 'string' ? (content as PushContent) : null;
  } catch {
    return null;
  }
}

/** Goes to the plant, where it can be cared for, in a window that is already open if there is one. */
async function openPlant(): Promise<void> {
  const [open] = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
  if (open === undefined) {
    await self.clients.openWindow('/');
    return;
  }
  open.postMessage('show-plant');
  await open.focus();
}

export {};
