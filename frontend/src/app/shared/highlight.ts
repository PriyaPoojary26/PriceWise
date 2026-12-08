import { Component, computed, input } from '@angular/core';

export interface TextPart {
  text: string;
  match: boolean;
}

/**
 * Splits text into parts, marking the words of a search, e.g. ("Apple iPhone 15 Pro", "iphone 15") →
 * "Apple ", [iPhone], " ", [15], " Pro". Matching ignores case, and a word also matches across a hyphen or
 * space, so "wh-1000xm5" marks "WH1000XM5" and the other way round.
 */
export function splitByQuery(text: string, query: string | null | undefined): TextPart[] {
  // Words, with decimals like "1.43" kept whole so the dot is marked too.
  const parts = (query ?? '').toLowerCase().match(/\d+(?:\.\d+)+|[a-z0-9]+/g) ?? [];
  // Neighbouring words joined too, so "wh-1000xm5" also marks "WH1000XM5" as one word.
  const joins = parts.flatMap((_, i) => parts.slice(i + 1).map((__, j) => parts.slice(i, i + j + 2).join('')));
  const words = [...new Set([...parts, ...joins])]
    .filter((w) => w.length >= 2)
    .sort((a, b) => b.length - a.length); // longest first, so "wh1000xm5" wins over "wh"
  if (!text || words.length === 0) {
    return [{ text, match: false }];
  }

  // Each word may have a hyphen or space between any two of its characters in the title.
  const pattern = words
    .map((w) => [...w].map((ch) => ch.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')).join('[-\\s]?'))
    .join('|');
  // Only from the start of a word (the same prefix rule the search uses), so "15" doesn't mark the end of "4150".
  const regex = new RegExp(`(?<![a-z0-9])(${pattern})`, 'gi');

  return text
    .split(regex)
    .filter((part) => part.length > 0)
    .map((part) => ({ text: part, match: new RegExp(`^(${pattern})$`, 'i').test(part) }));
}

/** Renders text with the searched-for words in <mark>. Safe: no HTML is built from strings. */
@Component({
  selector: 'app-highlight',
  template: `@for (part of parts(); track $index) {@if (part.match) {<mark>{{ part.text }}</mark>} @else {{{ part.text }}}}`,
})
export class Highlight {
  readonly text = input.required<string>();
  readonly query = input<string | null | undefined>('');

  protected readonly parts = computed(() => splitByQuery(this.text(), this.query()));
}
