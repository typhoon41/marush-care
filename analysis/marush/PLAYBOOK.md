# Uplift playbook: marush

The proven recipe from the Phase 2 pilot (2026-12-04, branch `modernize/phase-2-node26-styles`). It is written for someone who hasn't read the conversation that produced it. Later phases (Angular 21, the Angular 22 cut) extend it with what they discover.

## Environment facts

- **Repository, not a copy.** Each phase is a branch off `main` in the real repository (`modernize/phase-<n>-<topic>`), reviewed as a draft PR. The owner chose this over a `modernized/` copy. Commits follow Conventional Commits and end with an `AB#50` footer (`work-items` skill of the toolkit `conventions` plugin).
- **Node.** Local development and the Phase 1 baseline already run on Node 26.13.1. CI pins `NodeVersion` in `Deployment/Templates/build.yaml` (`26.x` since this phase). Production SSR runs whatever `node` is on the IIS host's PATH (`NodeJsRunnerService`). Node 26 is on the test host (owner, 2026-12-04); production still has to be confirmed before Phase 4.
- **Packages.** The app pins every dependency exactly in `Site/Gmf.Marush.Care.App/package.json`, so install with `npm install --save-exact <pkg>@<version>`. npm 11 prints `install-scripts` warnings (esbuild, lmdb, msgpackr-extract); they are expected and change nothing.
- **Lint in CI is `npm run lint:ci`** (eslint, then `stylelint "src/**/*.scss"`), never the auto-fixing `npm run lint`. The one eslint warning (the TODO in `field.ts`) is known.
- **The pipeline runs only on `main`.** A pull request gets no CI run, so the CI and test-deploy exit criteria are ticked after the merge (read the run over the anonymous REST API, see the project memory).
- **No `node_modules` sharing.** If `ng` disappears from `node_modules/@angular/cli/bin` (seen once), `npm ci` from the unchanged lock file restores it.

## Recipe for one front-end dependency unit

1. **Record before you change.** Run `npm run build` on the unchanged branch and copy `dist/browser` aside. That output is the oracle for "the bump changes nothing the visitor gets".
2. **Bump exactly:** `npm install --save-exact <pkg>@<version>`, then check `git diff package.json` shows only the intended lines.
3. **Run `npm run lint:ci`** and fix only what the bump broke. For stylelint 18 (`@typhoon41/stylelint-config` 1.2.0), stylistic rules live under `@stylistic/scss/*`. A disable comment for `@stylistic/max-line-length` must become `@stylistic/scss/max-line-length` (`_input.scss:1`, `_fonts.scss:1`).
4. **Prove the output.** Run `npm run build` again and `diff -rq <saved>/browser dist/browser`. An empty diff means the visitor-facing bundle is byte-identical. File names carry content hashes, so a changed hash is the first sign of a difference.
5. **Run the Phase 1 suite:** `npx ng test --watch=false` (136), `npm run test:ssr` after the build (216 cases in one node:test test), and from the repository root `dotnet build MarushCare.Ci.slnf -c Release --no-incremental` then `dotnet test Site/Gmf.Marush.Care.Api.Tests -c Release --no-build` (87). Compare the counts with `BASELINE.md`.
6. **Optional, to tell new findings from old:** `npx stylelint "src/**/*.scss" --report-needless-disables`, and the same with the previous config installed in a scratch folder (`--config <scratch>/old.json --config-basedir <scratch>`). Only the difference was caused by the bump.
7. **Commit one logical change per commit**, then tick the brief's criteria with a `Note:` and record any new delta in `DELTA_CATALOG.md`.

## Recipe for an Angular major (Phase 3, Angular 20 → 21)

1. Branch from `main` with a clean tree and `npm ci`. `ng update` refuses a dirty tree.
2. `NG_CLI_ANALYTICS=false npx ng update @angular/core@<n> @angular/cli@<n>` from the app folder. It installs a temporary CLI, rewrites `package.json`, reinstalls and runs the migrations. It takes over 10 minutes here, so run it in the background. It also bumps peers it knows (Vitest 3 → 4 for Angular 21).
3. Commit its output untouched (`build(deps): upgrade angular to <n> with ng update`), so the review sees exactly what the tool did.
4. Clean up only what the migration left in the files it touched. For v21 that is the blank first line where `CommonModule` was removed (19 files). Six other files already started with a blank line; leave them.
5. Run `npm run lint:ci`, `npx ng test --watch=false`, `npm run build -- --configuration=production`, `npm run test:ssr` and the API tests. They must match `BASELINE.md` exactly.
6. The optional migrations `ng update` lists (`use-application-builder`, `router-current-navigation`) aren't needed: the app already uses the application builder and never calls `getCurrentNavigation`.

## Recipe for the coordinated cut (Phase 4, Angular 21 → 22, TypeScript 6, lint 1.2.0)

1. `ng update @angular/core@22 @angular/cli@22` as in Phase 3 and commit its output untouched (`build(deps)!`).
2. By hand: remove `baseUrl` and prefix `paths` with `./`; remove `withFetch` and `withIncrementalHydration`; drop the `trustProxyHeaders` block and its TODO (§7).
3. Undo the migration's workarounds instead of keeping them: `model()` alone for two-way bindings (no `*Input` + `linkedSignal`), an `@if (x(); as y)` alias instead of `$safeNavigationMigration(...)!`, and no `extendedDiagnostics` suppressions.
4. Install `@typhoon41/eslint-config-angular` 1.2.0 and count the errors per rule (`npx eslint -f json`). `--fix` handles `prefer-service-decorator` and `template/prefer-template-literal`, but check that no `@Pipe` got `@Service()` (DELTA-022).
5. Fix the rest by rule, one commit each, and type-check after each (`npx tsc -p tsconfig.app.json --noEmit`). `inject-at-top` is mechanical for single-line fields; an `inject()` inside a constructor argument becomes a field. For `no-global-document`, check that the class is created by DI: a class made with `new` takes the document as a constructor argument instead (DELTA-025). `reactive-context-must-read-signal` on an immutable value object means plain `readonly` values.
6. Run the unit tests after every rule. Angular compiler errors (NG1006) and injection-context errors (NG0203) show up only there, not in `tsc`.
7. Build, run `test:ssr` and explain every difference before re-recording. Re-record only when the cause is proven to be serialization (DELTA-024).
8. Check the changed screens in a browser (API with the https profile plus `ng serve`; routes have no locale prefix in dev). Stop both servers afterwards.

## Errors met and their fixes

| Error | Cause | Fix |
|---|---|---|
| 5 × `Expected line length to be no more than 110 characters @stylistic/scss/max-line-length` | stylelint 18 renamed the rule, so the file-level disable no longer applied | Rename the disable to `@stylistic/scss/max-line-length` (DELTA-012) |
| `Needless disable for "selector-max-pseudo-class"` (only with `--report-needless-disables`) | 1.2.0 no longer reports that rule for `table-pagination.scss` | Removed in Phase 4 with the three older ones; DELTA-018 |
| `NG1006: Cannot apply more than one Angular decorator on an @Service class` | `eslint --fix` put `@Service()` on two pipes | DELTA-022 |
| `NG0203: The InjectionToken DocumentToken token injection failed` (date-picker specs) | `inject(DOCUMENT)` in a class created with `new` | DELTA-025 |

## What this pilot proved

- `@typhoon41/stylelint-config` 1.1.2 → 1.2.0 and `@typhoon41/scss-solutions` 0.2.1 → 0.2.4: `lint:ci` passes, and the production browser output (246 files, sr/en/ru) is byte-identical. The breakpoint rules are `body:before{content:"mobile"}` plus 930px → `tablet` and 1300px → `desktop`.
- Node 26 with `@types/node` 26.6.11: the build, lint, the 136 unit specs, the SSR check and the 87 API tests reproduce `BASELINE.md`. This is a target-only proof: the Phase 1 baseline itself was recorded on Node 26.13.1 locally, while CI ran it on Node 22.20.0.

## Open gaps

- The CI run and the test deploy on Node 26 happen after the merge; the brief's exit criterion stays open until then.
- Four needless stylelint disable comments (DELTA-018) are left for a lint clean-up.
