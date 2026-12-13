import { createHash } from 'node:crypto';
import { type IncomingMessage, type OutgoingHttpHeaders, request } from 'node:http';
import type { PageFacts } from './page-facts.ts';
import type { RouteRequest } from './route-request.ts';

// One request to the running server and the SEO-relevant facts of its answer.
export class PageSnapshot {
    static readonly requestTimeout = 30000;

    static readonly capture = (port: number, { host, path, acceptLanguage }: RouteRequest): Promise<PageFacts> =>
        new Promise((resolve, reject) => {
            const headers: OutgoingHttpHeaders = { host };
            if (acceptLanguage) {
                headers['accept-language'] = acceptLanguage;
            }
            const call = request({ host: '127.0.0.1', port, path: encodeURI(path), headers, timeout: PageSnapshot.requestTimeout },
                response => {
                    const chunks: Buffer[] = [];
                    response.on('data', (chunk: Buffer) => chunks.push(chunk));
                    response.on('end', () => resolve(PageSnapshot.of(response, Buffer.concat(chunks).toString('utf8'))));
                    response.on('error', reject);
                });
            call.on('timeout', () => call.destroy(new Error(`${host} ${path} timed out`)));
            call.on('error', reject);
            call.end();
        });

    private static readonly of = (response: IncomingMessage, body: string): PageFacts => {
        const contentType = response.headers['content-type'] ?? null;
        const html = /html/u.test(contentType ?? '');
        return {
            status: response.statusCode,
            location: PageSnapshot.decodedLocation(response.headers.location),
            contentType,
            lang: html ? PageSnapshot.attribute(/<html\b[^>]*>/u, 'lang', body) : null,
            title: html ? PageSnapshot.text(/<title[^>]*>([\s\S]*?)<\/title>/u, body) : null,
            description: html ? PageSnapshot.tagAttribute('meta', { name: 'description' }, 'content', body) : null,
            canonical: html ? PageSnapshot.tagAttribute('link', { rel: 'canonical' }, 'href', body) : null,
            h1: html ? PageSnapshot.text(/<h1\b[^>]*>([\s\S]*?)<\/h1>/u, body) : null,
            serverContext: html ? PageSnapshot.attribute(/<[a-z-]+\b[^>]*\bng-server-context="[^"]*"[^>]*>/u, 'ng-server-context', body) : null,
            serverRendered: body.includes('ng-server-context="ssr"'),
            inlineScriptHashes: html ? PageSnapshot.inlineScriptHashes(body) : []
        };
    };

    /** A data block (`application/ld+json`) and an empty script run nothing, so no policy needs to allow them. */
    private static readonly inlineScriptHashes = (body: string): string[] => [...new Set(
        [...body.matchAll(/<script\b([^>]*)>([\s\S]*?)<\/script>/gu)]
            .filter(([, attributes, content]) => content !== '' && PageSnapshot.runsAsScript(PageSnapshot.attributesOf(attributes)))
            .map(([, , content]) => `'sha256-${createHash('sha256').update(content, 'utf8').digest('base64')}'`))].sort();

    /** The HTML Standard's JavaScript MIME type essences: a script whose type matches one of them runs. */
    private static readonly javaScriptTypes = ['application/ecmascript', 'application/javascript',
        'application/x-ecmascript', 'application/x-javascript', 'text/ecmascript', 'text/javascript', 'text/javascript1.0',
        'text/javascript1.1', 'text/javascript1.2', 'text/javascript1.3', 'text/javascript1.4', 'text/javascript1.5',
        'text/jscript', 'text/livescript', 'text/x-ecmascript', 'text/x-javascript'];

    /** As the HTML Standard reads a script's type: an empty or missing type (or `language`) is classic JavaScript. */
    private static readonly runsAsScript = (attributes: Record<string, string | undefined>): boolean => {
        if (attributes['src'] !== undefined) {
            return false;
        }
        const type = (attributes['type'] ?? (attributes['language'] ? `text/${attributes['language']}` : '')).trim().toLowerCase();
        const essence = type.split(';')[0].trim();
        return type === '' || type === 'module' || PageSnapshot.javaScriptTypes.includes(essence);
    };

    private static readonly decodedLocation = (location: string | undefined): string | null => {
        if (!location) {
            return null;
        }
        try {
            return decodeURI(location);
        } catch {
            // A Location the server did not percent-encode validly is recorded as sent.
            return location;
        }
    };

    private static readonly attribute = (tagPattern: RegExp, name: string, body: string): string | null => {
        const tag = body.match(tagPattern)?.[0];
        return tag ? PageSnapshot.attributesOf(tag)[name] ?? null : null;
    };

    private static readonly tagAttribute = (tagName: string, required: Record<string, string>, name: string, body: string): string | null => {
        for (const [tag] of body.matchAll(new RegExp(`<${tagName}\\b[^>]*>`, 'gu'))) {
            const attributes = PageSnapshot.attributesOf(tag);
            if (Object.entries(required).every(([key, value]) => attributes[key] === value)) {
                return attributes[name] ?? null;
            }
        }
        return null;
    };

    /** A bare attribute (`content`) is the empty string, as `content=""` is; servers differ in which form they write. */
    private static readonly attributesOf = (tag: string): Record<string, string | undefined> => Object.fromEntries(
        [...tag.replace(/^<[\w-]+/u, '').matchAll(/([\w:-]+)(?:="([^"]*)")?/gu)]
            .map(([, key, value]) => [key, PageSnapshot.decoded(value ?? '')]));

    private static readonly text = (pattern: RegExp, body: string): string | null => {
        const match = body.match(pattern);
        return match ? PageSnapshot.decoded(match[1].replace(/<[^>]+>/gu, ' ')).replace(/\s+/gu, ' ').trim() : null;
    };

    private static readonly decoded = (value: string): string => value
        .replace(/&#(\d+);/gu, (_, code: string) => String.fromCodePoint(Number(code)))
        .replace(/&#x([\da-f]+);/giu, (_, code: string) => String.fromCodePoint(parseInt(code, 16)))
        .replace(/&quot;/gu, '"').replace(/&#39;/gu, '\'').replace(/&lt;/gu, '<').replace(/&gt;/gu, '>')
        .replace(/&nbsp;/gu, ' ').replace(/&amp;/gu, '&');
}
