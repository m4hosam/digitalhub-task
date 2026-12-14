import { provideHttpClient, withInterceptors, withNoXsrfProtection } from '@angular/common/http';
import { ApplicationConfig } from '@angular/core';
import { provideRouter, TitleStrategy, withInMemoryScrolling } from '@angular/router';
import { definePreset } from '@primeuix/themes';
import Aura from '@primeuix/themes/aura';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';
import { routes } from './app.routes';
import { LocalizedTitleStrategy } from './core/i18n/i18n';
import { apiErrorInterceptor } from './core/interceptors/api-error.interceptor';
import { apiSessionInterceptor } from './core/interceptors/api-session.interceptor';

const DigitalHubPreset = definePreset(Aura, {
  semantic: {
    primary: {
      50: '#eff8f3', 100: '#d8eee1', 200: '#b4ddc9', 300: '#84c6a9',
      400: '#54a889', 500: '#34896e', 600: '#246c55', 700: '#1d5947',
      800: '#184638', 900: '#143b30', 950: '#0b241d',
    },
    colorScheme: {
      light: {
        primary: {
          color: '{primary.700}',
          contrastColor: '#ffffff',
          hoverColor: '{primary.800}',
          activeColor: '{primary.900}',
        },
        formField: { borderColor: '#d5ded7', hoverBorderColor: '#a1b4a8' },
      },
    },
    focusRing: { width: '2px', style: 'solid', color: '{primary.600}', offset: '2px' },
  },
});

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(routes, withInMemoryScrolling({ scrollPositionRestoration: 'enabled' })),
    { provide: TitleStrategy, useClass: LocalizedTitleStrategy },
    // The backend issues a session-bound token in the response body instead of a readable cookie.
    provideHttpClient(withNoXsrfProtection(), withInterceptors([
      apiErrorInterceptor,
      apiSessionInterceptor,
    ])),
    providePrimeNG({ theme: { preset: DigitalHubPreset, options: { darkModeSelector: false } } }),
    ConfirmationService,
    MessageService,
  ],
};
