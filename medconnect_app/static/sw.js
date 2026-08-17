// Custom service worker for PWA updates - AGGRESSIVE VERSION
const CACHE_VERSION = 'v-' + Date.now(); // Always fresh cache
const CACHE_NAME = `medconnect-${CACHE_VERSION}`;

// Don't cache these files - always fetch fresh
const NEVER_CACHE = [
  'index.html',
  'flutter_bootstrap.js',
  'sw.js',
  '/api/',
];

// Listen for skip waiting message
self.addEventListener('message', (event) => {
  if (event.data && event.data.type === 'SKIP_WAITING') {
    console.log('SW: SKIP_WAITING - activating immediately');
    self.skipWaiting();
  }
});

// Install event - skip waiting immediately
self.addEventListener('install', (event) => {
  console.log('SW: Installing version', CACHE_VERSION);
  self.skipWaiting(); // Activate immediately, don't wait
});

// Activate event - clear ALL old caches and take control
self.addEventListener('activate', (event) => {
  console.log('SW: Activating version', CACHE_VERSION);
  event.waitUntil(
    Promise.all([
      // Delete ALL caches (aggressive cleanup)
      caches.keys().then((cacheNames) => {
        console.log('SW: Found', cacheNames.length, 'caches to delete');
        return Promise.all(
          cacheNames.map((cacheName) => {
            console.log('SW: Deleting cache:', cacheName);
            return caches.delete(cacheName);
          })
        );
      }),
      // Take control of all pages immediately
      self.clients.claim()
    ]).then(() => {
      console.log('SW: Activation complete, all caches cleared');
    })
  );
});

// Fetch event - NETWORK FIRST for everything critical
self.addEventListener('fetch', (event) => {
  const url = event.request.url;
  
  // Check if this URL should NEVER be cached
  const shouldNeverCache = NEVER_CACHE.some(pattern => url.includes(pattern));
  
  if (shouldNeverCache) {
    // Always fetch fresh, never cache
    console.log('SW: Fetching fresh (no cache):', url);
    event.respondWith(
      fetch(event.request, {
        cache: 'no-store' // Force no caching
      }).catch(() => {
        // On network failure, try cache as last resort
        return caches.match(event.request);
      })
    );
  } else if (url.includes('main.dart.js') || url.includes('flutter.js') || url.includes('.js')) {
    // JavaScript files: Network first with cache fallback
    event.respondWith(
      fetch(event.request, {
        cache: 'reload' // Bypass HTTP cache
      })
        .then((response) => {
          // Cache the new version
          const responseToCache = response.clone();
          caches.open(CACHE_NAME).then((cache) => {
            cache.put(event.request, responseToCache);
          });
          return response;
        })
        .catch(() => {
          // Fallback to cache
          return caches.match(event.request);
        })
    );
  } else {
    // Other assets: Try cache first, then network
    event.respondWith(
      caches.match(event.request).then((cachedResponse) => {
        return cachedResponse || fetch(event.request).then((response) => {
          const responseToCache = response.clone();
          caches.open(CACHE_NAME).then((cache) => {
            cache.put(event.request, responseToCache);
          });
          return response;
        });
      })
    );
  }
});
