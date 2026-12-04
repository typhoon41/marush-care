// One request the SSR check sends: which route it stands for, the Host header, the path and the Accept-Language.
export type RouteRequest = {
    readonly route: string;
    readonly host: string;
    readonly path: string;
    readonly acceptLanguage: string;
};
