// Moves the focus to an element and puts it in the middle of the screen. The browser's own scrolling
// on focus only brings the element to the edge, so the error box above a field could stay out of view,
// and in a phone an error box far above the button would not be scrolled to at all.
export function focusInView(element: HTMLElement | null) {
  if (!element) return;
  element.focus({ preventScroll: true });
  element.scrollIntoView({ block: 'center' });
}
