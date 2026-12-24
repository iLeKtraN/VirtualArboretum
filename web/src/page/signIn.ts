import { api, RefusedError, SignedOutError } from './api';
import { make, type View } from './html';

export function signInView(onSignedIn: () => void): View {
  const password = make('input', { id: 'password', type: 'password', autocomplete: 'current-password', required: true });
  const problem = make('p', { class: 'problem', role: 'alert' });
  const button = make('button', { class: 'main-action' }, 'Sign in');

  const signIn = async (event: Event) => {
    event.preventDefault();
    button.disabled = true;
    problem.textContent = '';
    try {
      await api.signIn(password.value);
      onSignedIn();
    } catch (error) {
      problem.textContent = error instanceof SignedOutError ? "That isn't the password."
        : error instanceof RefusedError ? error.message
        : "Can't reach the arboretum. Check your connection and try again.";
      password.select();
    } finally {
      button.disabled = false;
    }
  };

  const form = make('form', { onsubmit: signIn }, make('label', { for: 'password' }, 'Password'), password, problem, button);
  return { element: make('main', { class: 'sign-in' }, make('h1', {}, 'Arboretum'), form) };
}
