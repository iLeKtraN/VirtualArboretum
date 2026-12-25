import { api } from './api';

/** Getting notices on this device when the page is closed. The browser keeps the subscription, and `worker/` shows what comes. */

const storageKey = 'arboretum-device';

/** What this browser was last added as. */
interface Kept {
  id: number;
  endpoint: string;
}

/** Why this browser can't get notices, or null if it can. */
export function findObstacle(): 'not_secure' | 'not_supported' | 'blocked' | null {
  if (!isSecureContext) {
    return 'not_secure';
  }
  if (!('serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window)) {
    return 'not_supported';
  }
  return Notification.permission === 'denied' ? 'blocked' : null;
}

/** The id this browser was added under, which the server may have removed since. */
export const deviceId = (): number | null => readKept()?.id ?? null;

/** Asks the browser for permission, which has to follow a tap. False if the gardener said no. */
export async function addDevice(publicKey: string, label: string): Promise<boolean> {
  if ((await Notification.requestPermission()) !== 'granted') {
    return false;
  }
  await subscribe(publicKey, label);
  return true;
}

export async function removeDevice(id: number): Promise<void> {
  await api.removeDevice(id);
  if (id === deviceId()) {
    localStorage.removeItem(storageKey);
    const registration = await navigator.serviceWorker.getRegistration();
    await (await registration?.pushManager.getSubscription())?.unsubscribe();
  }
}

/** Browsers now and then replace a subscription, and notices would stop. This tells the server the new one. */
export async function keepDevice(): Promise<void> {
  const kept = readKept();
  if (kept === null || findObstacle() !== null || Notification.permission !== 'granted') {
    return;
  }
  try {
    const { publicKey, devices } = await api.getPush();
    const registration = await navigator.serviceWorker.getRegistration();
    const current = await registration?.pushManager.getSubscription();
    const device = devices.find(({ id }) => id === kept.id);
    const isSame = current?.endpoint === kept.endpoint && keyOf(current) === publicKey;
    if (publicKey !== null && device !== undefined && !isSame) {
      await subscribe(publicKey, device.label ?? '');
      if (deviceId() !== kept.id) {
        await api.removeDevice(kept.id);
      }
    }
  } catch (error) {
    console.error(error); // it is tried again the next time the page opens
  }
}

async function subscribe(publicKey: string, label: string): Promise<void> {
  await navigator.serviceWorker.register('/worker.js');
  const { pushManager } = await navigator.serviceWorker.ready;
  const old = await pushManager.getSubscription();
  if (old !== null && keyOf(old) !== publicKey) {
    await old.unsubscribe();
  }
  const subscription = await pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: publicKey });
  const id = await api.addDevice(subscription.toJSON(), label);
  localStorage.setItem(storageKey, JSON.stringify({ id, endpoint: subscription.endpoint } satisfies Kept));
}

function keyOf(subscription: PushSubscription): string {
  const key = subscription.options.applicationServerKey;
  return key === null ? '' : btoa(String.fromCharCode(...new Uint8Array(key))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
}

function readKept(): Kept | null {
  try {
    return JSON.parse(localStorage.getItem(storageKey) ?? 'null') as Kept | null;
  } catch {
    return null;
  }
}

/** A first guess at what to call this device. */
export function guessLabel(agent: string): string {
  const names: [RegExp, string][] = [
    [/iPhone/, 'iPhone'], [/iPad/, 'iPad'], [/Android.*Mobile/, 'Android phone'], [/Android/, 'Android tablet'],
    [/Windows/, 'Windows computer'], [/Mac OS/, 'Mac'], [/Linux|CrOS/, 'Computer'],
  ];
  return names.find(([pattern]) => pattern.test(agent))?.[1] ?? 'This device';
}
