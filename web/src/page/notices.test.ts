import { expect, test } from 'vitest';
import type { NoticeOptions, NoticeRule } from './api';
import { guessLabel } from './device';
import { isTold, readChoices, writeRules } from './noticeChoices';

const named = (code: string) => ({ code, name: code, description: '' });
const options: NoticeOptions = {
  channels: [{ ...named('in_app'), defaultMinLevel: 'info' }, { ...named('web_push'), defaultMinLevel: 'important' }],
  levels: ['info', 'notable', 'important', 'urgent'].map(named),
  categories: ['care', 'growth'].map(named),
  kinds: [
    { ...named('needs_water'), category: 'care', level: 'important' },
    { ...named('recovered'), category: 'care', level: 'info' },
    { ...named('stage_changed'), category: 'growth', level: 'notable' },
  ],
};
const rule = (changes: Partial<NoticeRule>): NoticeRule => ({ channel: 'web_push', category: null, kind: null, minLevel: 'info', isEnabled: true, ...changes });

test('without rules a channel follows its default, and that needs no rules', () => {
  const choices = readChoices(options, [], 'web_push');
  expect(choices).toEqual({ level: 'important', kinds: new Map() });
  expect(writeRules(options, 'web_push', choices)).toEqual([]);
});

test.each([
  ['a level', [rule({ minLevel: 'notable' })]],
  ['nothing', [rule({ isEnabled: false })]],
  ['kinds', [rule({ kind: 'recovered' }), rule({ kind: 'needs_water', isEnabled: false })]],
  ['nothing but one kind', [rule({ isEnabled: false }), rule({ kind: 'needs_water' })]],
])('what was saved comes back the same: %s', (_, rules) => {
  expect(new Set(writeRules(options, 'web_push', readChoices(options, rules, 'web_push')))).toEqual(new Set(rules));
});

test('a rule for a category shows as its kinds, unless a kind has its own', () => {
  const rules = [rule({ category: 'care', minLevel: 'important' }), rule({ kind: 'recovered' })];
  expect(readChoices(options, rules, 'web_push').kinds).toEqual(new Map([['needs_water', 'always'], ['recovered', 'always']]));
  expect(readChoices(options, rules.slice(0, 1), 'web_push').kinds.get('recovered')).toBe('never');
});

test('channels keep to their own rules', () =>
  expect(readChoices(options, [rule({ minLevel: 'urgent' })], 'in_app').level).toBe('info'));

test('a kind is told about from its level up', () => {
  expect(isTold(options, 'stage_changed', 'notable')).toBe(true);
  expect(isTold(options, 'stage_changed', 'important')).toBe(false);
  expect(isTold(options, 'needs_water', 'nothing')).toBe(false);
});

test.each([
  ['Mozilla/5.0 (Linux; Android 16; Pixel 7) AppleWebKit/537.36 Chrome/140 Mobile Safari/537.36', 'Android phone'],
  ['Mozilla/5.0 (iPhone; CPU iPhone OS 26_0 like Mac OS X)', 'iPhone'],
  ['Mozilla/5.0 (Windows NT 10.0; Win64; x64)', 'Windows computer'],
  ['something else', 'This device'],
])('%s is called %s', (agent, label) => expect(guessLabel(agent)).toBe(label));
