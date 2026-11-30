import assert from 'node:assert/strict';
import { test } from 'node:test';
import { SsrSnapshot } from './ssr-snapshot.ts';

test('the built server answers every route and host as recorded in the baseline', async context => {
    const baseline = SsrSnapshot.baseline();

    const actual = await SsrSnapshot.capture();

    const executed = Object.keys(actual.entries).length;
    context.diagnostic(`cases executed: ${executed}, by status: ${JSON.stringify(SsrSnapshot.summary(actual))}`);
    assert.ok(executed > 0, 'No route was requested, so nothing was proven.');
    const differences = SsrSnapshot.differences(baseline, actual);
    assert.equal(differences.length, 0, `The SSR output differs from tests/ssr/baseline.json:\n${differences.join('\n')}`);
});
