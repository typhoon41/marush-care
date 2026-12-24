import { mergeApplicationConfig, ApplicationConfig, inject, LOCALE_ID, REQUEST } from '@angular/core';
import { provideServerRendering, withRoutes } from '@angular/ssr';
import { serverRoutes } from '@shared/routes/server-routes';
import { appConfig } from './application-configuration';

const serverConfig: ApplicationConfig = {
  providers: [
    provideServerRendering(withRoutes(serverRoutes)),
    {
      provide: LOCALE_ID,
      useFactory: () => {
        const request = inject(REQUEST);
        const match = request?.url.match(/\/(sr|en|ru)\//u);
        return match ? match[1] : 'sr';
      }
    }
  ]
};

export const config = mergeApplicationConfig(appConfig, serverConfig);
