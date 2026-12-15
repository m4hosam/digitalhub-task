import { afterNextRender, Injector } from '@angular/core';

/**
 * After the next render, returns focus to the element that opened a dialog, or to a fallback
 * (usually a page heading) when that element has been removed or disabled in the meantime.
 */
export function restoreFocus(
  injector: Injector,
  trigger: HTMLElement | undefined,
  fallback: () => HTMLElement | undefined,
): void {
  afterNextRender(() => {
    const target = trigger?.isConnected && !trigger.matches(':disabled') ? trigger : fallback();
    target?.focus({ preventScroll: true });
  }, { injector });
}
