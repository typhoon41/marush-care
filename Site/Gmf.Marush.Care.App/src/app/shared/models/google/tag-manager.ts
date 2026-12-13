import { Renderer2 } from '@angular/core';

type TaggedWindow = Window & { dataLayer?: object[] };

/**
 * Google's container snippet, written as code: the site's Content-Security-Policy runs no inline script it does not
 * list by hash, so the loader is a script with a source instead of one with a body.
 */
export const setupGoogleAnalytics = (renderer: Renderer2) => {
  const containerId = 'GTM-PZDMH3W3';
  const tagged: TaggedWindow = window;
  tagged.dataLayer = tagged.dataLayer ?? [];
  tagged.dataLayer.push({ 'gtm.start': new Date().getTime(), event: 'gtm.js' });

  const script = renderer.createElement('script') as HTMLScriptElement;
  script.async = true;
  script.src = `https://www.googletagmanager.com/gtm.js?id=${containerId}`;
  renderer.appendChild(document.head, script);
};
