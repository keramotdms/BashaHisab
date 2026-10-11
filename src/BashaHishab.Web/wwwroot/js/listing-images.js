function showImageFallback(image) {
  if (!(image instanceof HTMLImageElement) || !image.hasAttribute('data-listing-image')) return;
  image.hidden = true;
  const fallback = image.parentElement?.querySelector('[data-image-fallback]');
  if (fallback) fallback.hidden = false;
}
document.addEventListener('error', (event) => showImageFallback(event.target), true);
document.addEventListener('DOMContentLoaded', () => {
  const galleryImages = [...document.querySelectorAll('.detail-gallery img[data-listing-image]')];
  if (galleryImages.length) {
    const dialog = document.createElement('dialog'); dialog.className = 'listing-photo-dialog';
    dialog.setAttribute('aria-label', 'Listing photos');
    const controls = document.createElement('div'); controls.className = 'photo-controls';
    const previous = document.createElement('button'); previous.type = 'button'; previous.textContent = 'Previous photo';
    const next = document.createElement('button'); next.type = 'button'; next.textContent = 'Next photo';
    const close = document.createElement('button'); close.type = 'button'; close.textContent = 'Close';
    const position = document.createElement('p'); position.setAttribute('aria-live', 'polite');
    const enlarged = document.createElement('img');
    controls.append(previous, next, close); dialog.append(controls, enlarged, position); document.body.append(dialog);
    let current = 0;
    let opener;
    const availableImages = () => galleryImages.filter(image => !image.hidden && image.naturalWidth > 0);
    const show = index => {
      const images = availableImages();
      if (!images.length) { dialog.close(); return; }
      current = (index + images.length) % images.length;
      enlarged.src = images[current].currentSrc || images[current].src; enlarged.alt = images[current].alt;
      position.textContent = `Photo ${current + 1} of ${images.length} · ${images[current].alt}`;
      previous.disabled = next.disabled = images.length < 2;
    };
    previous.addEventListener('click', () => show(current - 1)); next.addEventListener('click', () => show(current + 1));
    close.addEventListener('click', () => dialog.close());
    dialog.addEventListener('close', () => opener?.focus());
    dialog.addEventListener('keydown', event => {
      if (event.key === 'ArrowLeft') { event.preventDefault(); show(current - 1); }
      if (event.key === 'ArrowRight') { event.preventDefault(); show(current + 1); }
    });
    enlarged.addEventListener('error', () => { enlarged.removeAttribute('src'); position.textContent = 'Photo unavailable. Close the viewer and try another image.'; });
    galleryImages.forEach(image => {
      const button = document.createElement('button'); button.type = 'button'; button.className = 'photo-enlarge';
      button.textContent = 'View larger'; button.setAttribute('aria-label', `View larger: ${image.alt}`);
      button.disabled = !image.naturalWidth;
      image.addEventListener('load', () => { button.disabled = false; });
      image.after(button);
      image.addEventListener('error', () => { button.hidden = true; });
      if (image.complete && !image.naturalWidth) button.hidden = true;
      button.addEventListener('click', () => {
        if (typeof dialog.showModal !== 'function') return;
        opener = button; show(availableImages().indexOf(image)); dialog.showModal();
      });
    });
  }
  document.querySelectorAll('img[data-listing-image]').forEach((image) => {
    if (image.complete && image.naturalWidth === 0) showImageFallback(image);
  });
  document.querySelectorAll('input[type=file][name=File]').forEach((input) => {
    const feedback = document.createElement('p'); feedback.className = 'field-help'; feedback.setAttribute('role', 'status');
    const preview = document.createElement('img'); preview.className = 'upload-preview'; preview.alt = 'Selected image preview'; preview.hidden = true;
    input.closest('label').after(feedback, preview);
    let objectUrl;
    input.addEventListener('change', () => {
      if (objectUrl) URL.revokeObjectURL(objectUrl);
      objectUrl = undefined; preview.removeAttribute('src'); preview.hidden = true; input.setCustomValidity(''); feedback.textContent = '';
      const file = input.files?.[0];
      if (!file) return;
      if (file.size > 4194304) input.setCustomValidity('Choose an image no larger than 4 MB (4,194,304 bytes).');
      else if (file.type && !['image/jpeg', 'image/png'].includes(file.type)) input.setCustomValidity('Choose a JPEG or PNG image.');
      if (input.validationMessage) { feedback.textContent = input.validationMessage; return; }
      feedback.textContent = `${file.name} · ${(file.size / 1048576).toFixed(2)} MB · ready to upload`;
      objectUrl = URL.createObjectURL(file); preview.src = objectUrl; preview.hidden = false;
    });
    preview.addEventListener('error', () => { preview.hidden = true; feedback.textContent = 'Preview unavailable. The server will validate the uploaded file.'; });
    window.addEventListener('pagehide', () => { if (objectUrl) URL.revokeObjectURL(objectUrl); });
  });
});
