// The SEO-relevant facts of one server answer, as recorded in tests/ssr/baseline.json.
export type PageFacts = {
    readonly status: number | undefined;
    readonly location: string | null;
    readonly contentType: string | null;
    readonly lang: string | null;
    readonly title: string | null;
    readonly description: string | null;
    readonly canonical: string | null;
    readonly h1: string | null;
    readonly serverContext: string | null;
    readonly serverRendered: boolean;
    /** The scripts the page runs inline, written as the Content-Security-Policy in web.config must list them. */
    readonly inlineScriptHashes: readonly string[];
};
