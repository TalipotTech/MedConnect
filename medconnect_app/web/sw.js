// Custom service worker for PWA updates
const CACHE_VERSION = 'v1';
const CACHE_NAME = `medconnect-${CACHE_VERSION}`;

// Listen for skip waiting message
self.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'SKIP_WAITING') {
    console.log('Service worker: SKIP_WAITING received');
    self.skipWaiting();
  }
});

// Activate event - take control immediately
self.addEventListener('activate', (event) => {
  console.log('Service worker: Activating new version');
  event.waitUntil(
    Promise.all([
      // Delete old caches
      caches.keys().then((cacheNames) => {
        return Promise.all(
          cacheNames.map((cacheName) => {
            if (cacheName !== CACHE_NAME) {
              console.log('Service worker: Deleting old cache:', cacheName);
              return caches.delete(cacheName);
            }
          })
        );
      }),
      // Take control of all clients immediately
      self.clients.claim()
    ])
  );
});

// Install event
self.addEventListener('install', (event) => {
  console.log('Service worker: Installing new version');
  // Skip waiting immediately to activate faster
  self.skipWaiting();
});

// Fetch event - network first, fallback to cache
self.addEventListener('fetch', (event) => {
  // For Flutter assets and API calls, use network first
  if (event.request.url.includes('/api/') || 
      event.request.url.includes('main.dart.js') ||
      event.request.url.includes('flutter.js')) {
    event.respondWith(
      fetch(event.request)
        .then((response) => {
          // Clone the response before caching
          const responseToCache = response.clone();
          caches.open(CACHE_NAME).then((cache) => {
            cache.put(event.request, responseToCache);
          });
          return response;
        })
        .catch(() => {
          return caches.match(event.request);
        })
    );
  } else {
    // For other resources, try cache first
    event.respondWith(
      caches.match(event.request).then((response) => {
        return response || fetch(event.request);
      })
    );
  }
});
