import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { AppComponent } from './app/app.component';

// A negative silent response establishes no identity. Stay on the local sign-in page.
if (location.pathname === '/auth/callback' && new URLSearchParams(location.search).has('error')) {
  history.replaceState(null, '', '/?login=1');
}

bootstrapApplication(AppComponent, appConfig)
  .catch((err) => console.error(err));
