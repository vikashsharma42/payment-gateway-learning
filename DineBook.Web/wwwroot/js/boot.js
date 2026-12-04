// Marks the page as script-enabled before the first paint, so loading placeholders only show when they can finish.
// Kept to two lines so it adds no delay. Loaded from the head because it must run before the first paint. No inline scripts (CSP).
document.documentElement.classList.remove('no-js');
document.documentElement.classList.add('js');
