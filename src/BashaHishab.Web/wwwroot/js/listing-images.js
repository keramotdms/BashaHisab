function showImageFallback(image) {
  if (!(image instanceof HTMLImageElement) || !image.hasAttribute('data-listing-image')) return;
  image.hidden = true;
  const fallback = image.parentElement?.querySelector('[data-image-fallback]');
  if (fallback) fallback.hidden = false;
}
document.addEventListener('error', (event) => showImageFallback(event.target), true);
document.addEventListener('DOMContentLoaded', () => {
  document.querySelectorAll('img[data-listing-image]').forEach((image) => {
    if (image.complete && image.naturalWidth === 0) showImageFallback(image);
  });
});
