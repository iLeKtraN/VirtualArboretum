import type { NoticeOptions, NoticeRule } from './api';

/** What a gardener chose on one channel, as the settings show it. The server keeps it as rules. */
export interface Choices {
  /** The lowest level to tell about, or `nothing`. */
  level: string;
  /** Kinds that are always or never told about, whatever their level. */
  kinds: Map<string, 'always' | 'never'>;
}

export const nothing = 'nothing';

/** Whether a kind is told about if it only follows the level. */
export function isTold(options: NoticeOptions, kind: string, level: string): boolean {
  return level !== nothing && rank(options, levelOf(options, kind)) >= rank(options, level);
}

export function readChoices(options: NoticeOptions, rules: readonly NoticeRule[], channel: string): Choices {
  const own = rules.filter((rule) => rule.channel === channel);
  const general = own.find((rule) => rule.category === null && rule.kind === null);
  const level = general === undefined ? options.channels.find(({ code }) => code === channel)!.defaultMinLevel
    : general.isEnabled ? general.minLevel : nothing;

  const kinds: Choices['kinds'] = new Map();
  for (const kind of options.kinds) {
    const rule = own.find((one) => one.kind === kind.code) ?? own.find((one) => one.category === kind.category);
    if (rule !== undefined) {
      kinds.set(kind.code, rule.isEnabled && isTold(options, kind.code, rule.minLevel) ? 'always' : 'never');
    }
  }
  return { level, kinds };
}

/** Only what differs from the channel's own default becomes a rule. */
export function writeRules(options: NoticeOptions, channel: string, { level, kinds }: Choices): NoticeRule[] {
  const lowest = options.levels[0]!.code;
  const rules: NoticeRule[] = Array.from(kinds, ([kind, choice]) =>
    ({ channel, category: null, kind, minLevel: lowest, isEnabled: choice === 'always' }));
  if (level !== options.channels.find(({ code }) => code === channel)!.defaultMinLevel) {
    rules.unshift({ channel, category: null, kind: null, minLevel: level === nothing ? lowest : level, isEnabled: level !== nothing });
  }
  return rules;
}

const levelOf = (options: NoticeOptions, kind: string): string => options.kinds.find(({ code }) => code === kind)!.level;

const rank = (options: NoticeOptions, level: string): number => options.levels.findIndex(({ code }) => code === level);
