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

    /**
     * Every source letting an inline script run (hashes, nonces, `'unsafe-inline'`) in any directive that governs
     * scripts: `script-src-elem` and `script-src-attr` where present, `script-src`, and `default-src` without it.
     */
    readonly inlineScriptAllowances = (): string[] => [...new Set(this.scriptDirectives()
        .flatMap(name => this.directives.get(name) ?? [])
        .filter(source => /^'(sha(256|384|512)-|nonce-|unsafe-inline')/u.test(source)))].sort();

    private readonly scriptDirectives = (): string[] => this.directives.has('script-src')
        ? ['script-src-elem', 'script-src-attr', 'script-src']
        : ['script-src-elem', 'script-src-attr', 'default-src'];
}
