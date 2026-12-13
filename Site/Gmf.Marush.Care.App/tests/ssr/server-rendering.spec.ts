import assert from 'node:assert/strict';
import { before, test } from 'node:test';
import { ContentSecurityPolicy } from './content-security-policy.ts';
import { type Snapshot, SsrSnapshot } from './ssr-snapshot.ts';

let actual: Snapshot = { entries: {} };

before(async () => {
    actual = await SsrSnapshot.capture();
});

test('the built server answers every route and host as recorded in the baseline', context => {
    const baseline = SsrSnapshot.baseline();

    const executed = Object.keys(actual.entries).length;
    context.diagnostic(`cases executed: ${executed}, by status: ${JSON.stringify(SsrSnapshot.summary(actual))}`);
    assert.ok(executed > 0, 'No route was requested, so nothing was proven.');
    const differences = SsrSnapshot.differences(baseline, actual);
    assert.equal(differences.length, 0, `The SSR output differs from tests/ssr/baseline.json:\n${differences.join('\n')}`);
});

test('web.config allows exactly the inline scripts the server writes', () => {
    const webConfig = ContentSecurityPolicy.webConfigPath(SsrSnapshot.appRoot);

    const allowed = new ContentSecurityPolicy(webConfig).inlineScriptAllowances();

    assert.deepEqual(allowed, SsrSnapshot.inlineScriptHashes(actual),
        `script-src in ${webConfig} must allow inline scripts only by the hashes of exactly those the built server writes.`);
});
