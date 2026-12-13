import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import type { PageFacts } from './page-facts.ts';
import { PageSnapshot } from './page-snapshot.ts';
import { RouteMatrix } from './route-matrix.ts';
import type { RouteRequest } from './route-request.ts';
import { ServerProcess } from './server-process.ts';

type Entry = PageFacts & { readonly route: string };
export type Snapshot = { readonly entries: Record<string, Entry> };

// Captures every route x host answer of the built server, and compares a capture with the recorded baseline.
export class SsrSnapshot {
    static readonly appRoot = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
    static readonly baselinePath = join(dirname(fileURLToPath(import.meta.url)), 'baseline.json');

    static readonly capture = async (): Promise<Snapshot> => {
        const server = new ServerProcess(SsrSnapshot.appRoot);
        try {
            const port = await server.start();
            const entries: Record<string, Entry> = {};
            for (const route of new RouteMatrix(SsrSnapshot.appRoot).requests()) {
                entries[SsrSnapshot.keyOf(route)] = { route: route.route, ...await PageSnapshot.capture(port, route) };
            }
            return { entries };
        } finally {
            await server.stopped();
        }
    };

    static readonly record = async (): Promise<Snapshot> => {
        const snapshot = await SsrSnapshot.capture();
        writeFileSync(SsrSnapshot.baselinePath, `${JSON.stringify(snapshot, null, 2)}\n`, 'utf8');
        return snapshot;
    };

    static readonly baseline = (): Snapshot => {
        if (!existsSync(SsrSnapshot.baselinePath)) {
            throw new Error(`${SsrSnapshot.baselinePath} is missing: run "npm run test:ssr:record" against the reference build first.`);
        }
        const baseline = JSON.parse(readFileSync(SsrSnapshot.baselinePath, 'utf8')) as Partial<Snapshot>;
        if (!baseline.entries || Object.keys(baseline.entries).length === 0) {
            throw new Error(`${SsrSnapshot.baselinePath} has no entries, so it proves nothing.`);
        }
        return { entries: baseline.entries };
    };

    static readonly differences = (expected: Snapshot, actual: Snapshot): string[] => {
        const keys = [...new Set([...Object.keys(expected.entries), ...Object.keys(actual.entries)])].sort();
        return keys.flatMap(key => SsrSnapshot.differencesOf(key, expected.entries[key], actual.entries[key]));
    };

    static readonly summary = ({ entries }: Snapshot): Record<string, number> => {
        const byStatus: Record<string, number> = {};
        for (const entry of Object.values(entries)) {
            const kind = `${entry.status}${entry.serverRendered ? ' ssr' : ''}`;
            byStatus[kind] = (byStatus[kind] ?? 0) + 1;
        }
        return byStatus;
    };

    static readonly inlineScriptHashes = ({ entries }: Snapshot): string[] =>
        [...new Set(Object.values(entries).flatMap(entry => entry.inlineScriptHashes))].sort();

    private static readonly keyOf = ({ host, path, acceptLanguage }: RouteRequest): string =>
        `${host} ${path}${acceptLanguage ? ` [accept-language: ${acceptLanguage}]` : ''}`;

    private static readonly differencesOf = (key: string, before: Entry | undefined, after: Entry | undefined): string[] => {
        if (!after) {
            return [`- ${key}: in the baseline, not requested any more`];
        }
        if (!before) {
            return [`+ ${key}: requested now, not in the baseline`];
        }
        const fields = [...new Set([...Object.keys(before), ...Object.keys(after)])] as (keyof Entry)[];
        return fields
            .filter(field => JSON.stringify(before[field]) !== JSON.stringify(after[field]))
            .map(field => `~ ${key} ${field}: ${JSON.stringify(before[field])} -> ${JSON.stringify(after[field])}`);
    };
}
