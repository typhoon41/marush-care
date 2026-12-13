import { readFileSync } from 'node:fs';
import { join } from 'node:path';

// The Content-Security-Policy IIS sends with every answer, read from the API's web.config.
export class ContentSecurityPolicy {
    static readonly webConfigPath = (appRoot: string): string => join(appRoot, '..', 'Gmf.Marush.Care.Api', 'web.config');

    private readonly directives: Map<string, string[]>;

    constructor(webConfigPath: string) {
        const policy = readFileSync(webConfigPath, 'utf8').match(/name="Content-Security-Policy" value="([^"]*)"/u)?.[1];
        if (!policy) {
            throw new Error(`${webConfigPath} declares no Content-Security-Policy.`);
        }
        this.directives = new Map(policy.split(';')
            .map(directive => directive.trim().split(/\s+/u))
            .filter(([name]) => name)
            .map(([name, ...sources]) => [name, sources]));
    }

    /** Every `script-src` source letting an inline script run: hashes, nonces and `'unsafe-inline'` itself. */
    readonly inlineScriptAllowances = (): string[] => (this.directives.get('script-src') ?? [])
        .filter(source => /^'(sha(256|384|512)-|nonce-|unsafe-inline')/u.test(source))
        .sort();
}
