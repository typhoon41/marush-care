import { readFileSync } from 'node:fs';
import { join } from 'node:path';
import type { RouteRequest } from './route-request.ts';

type DeclaredRoute = { readonly key: string; readonly literal: string | undefined; readonly messageId: string | undefined };
type LocalizedPath = { readonly route: string; readonly path: string };
type Messages = Record<string, string | undefined>;

// Every public and admin route the built server answers, derived from the sources so a route change shows up as a diff.
export class RouteMatrix {
    static readonly hosts = ['localhost', 'marushcare.com', 'test.marushcare.com', 'evil.example'];
    static readonly rootLanguages = ['', 'en', 'ru'];
    static readonly unknownPath = 'nepostojeca-stranica';
    static readonly sampleClientId = '1';

    private readonly appRoot: string;

    constructor(appRoot: string) {
        this.appRoot = appRoot;
    }

    readonly requests = (): RouteRequest[] => RouteMatrix.hosts.flatMap(host => [
        ...RouteMatrix.rootLanguages.map(acceptLanguage => ({ route: 'root', host, path: '/', acceptLanguage })),
        ...this.locales().flatMap(locale => this.localizedPaths(locale)
            .map(({ route, path }) => ({ route, host, path: `/${locale}/${path}`, acceptLanguage: '' })))
    ]);

    private readonly locales = (): string[] => {
        const { i18n } = this.readJson<{ projects: { marush: { i18n: { sourceLocale: string; locales: object } } } }>('angular.json')
            .projects.marush;
        return [i18n.sourceLocale, ...Object.keys(i18n.locales)];
    };

    private readonly localizedPaths = (locale: string): LocalizedPath[] => {
        const messages = this.messagesOf(locale);
        const declared = this.declaredRoutes().map(({ key, literal, messageId }) => {
            const path = literal ?? (messageId ? messages[messageId] : undefined);
            if (path === undefined) {
                throw new Error(`Route "${key}" uses message "${messageId}", missing from the ${locale} locale file.`);
            }
            return { route: key, path: path.replace(':id', RouteMatrix.sampleClientId) };
        });
        const errors = RouteMatrix.errorTypes(messages)
            .map(errorType => ({ route: `error/${errorType}`, path: `${messages['routes.error']}/${messages[`routes.error.${errorType}`]}` }));
        return [{ route: 'locale-root', path: '' }, ...declared, ...errors, { route: 'unknown', path: RouteMatrix.unknownPath }];
    };

    private readonly declaredRoutes = (): DeclaredRoute[] => {
        const directory = join(this.appRoot, 'src', 'app', 'shared', 'routes');
        const sources = ['routes.ts', 'appointment-routes.ts', 'admin-routes.ts']
            .map(file => readFileSync(join(directory, file), 'utf8')).join('\n');
        const declarations = [...sources.matchAll(/lazyRoute\('([^']+)',\s*(?:'([^']+)'|\$localize`:@@([^:]+):[^`]*`|this\.home\(\))/gu)];
        if (declarations.length === 0) {
            throw new Error('No lazyRoute declarations found; the route sources changed shape.');
        }
        return declarations.map(([, key, literal, messageId]) => ({
            key,
            literal,
            messageId: literal ? undefined : messageId ?? 'routes.home'
        }));
    };

    private readonly messagesOf = (locale: string): Messages => {
        const file = locale === this.locales()[0] ? 'messages.json' : `messages.${locale}.json`;
        return this.readJson<{ translations: Messages }>(join('src', 'locale', file)).translations;
    };

    private readonly readJson = <T>(relativePath: string): T => JSON.parse(readFileSync(join(this.appRoot, relativePath), 'utf8')) as T;

    private static readonly errorTypes = (messages: Messages): string[] => Object.keys(messages)
        .filter(id => /^routes\.error\.[a-z-]+$/u.test(id))
        .map(id => id.substring('routes.error.'.length))
        .sort();
}
