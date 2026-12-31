# PWA and Offline Behaviour

The React frontend includes a web app manifest and service worker. On HTTPS-capable browsers, users can install the app to their home screen. The service worker caches only the static application shell and manifest. API requests are explicitly excluded from service-worker caching so authenticated HR, payroll, attendance and personal data are not stored in the offline cache.

Offline support is shell-only. Signing in and loading or updating ERP records still requires a network connection. Push notifications and background synchronization are not implemented.
