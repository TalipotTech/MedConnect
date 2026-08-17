import 'dart:async';
import 'dart:html' as html;
import 'package:flutter/foundation.dart';

class PwaUpdateService {
  static final PwaUpdateService _instance = PwaUpdateService._internal();
  factory PwaUpdateService() => _instance;
  PwaUpdateService._internal();

  final _updateAvailableController = StreamController<bool>.broadcast();
  Stream<bool> get updateAvailable => _updateAvailableController.stream;

  bool _hasUpdate = false;
  bool get hasUpdate => _hasUpdate;

  Timer? _checkTimer;

  /// Initialize PWA update checking
  void initialize() {
    if (kIsWeb) {
      // TEMPORARILY DISABLED - Causing errors
      // Check for updates every 30 seconds
      // _checkTimer = Timer.periodic(const Duration(seconds: 30), (_) {
      //   checkForUpdates();
      // });

      // Initial check
      // checkForUpdates();

      // Listen for service worker updates
      // _listenForServiceWorkerUpdates();
      
      print('PWA update service initialized (update checking disabled)');
    }
  }

  /// Check if a new version is available
  void checkForUpdates() {
    if (!kIsWeb) return;

    try {
      // Check if service worker is supported
      if (html.window.navigator.serviceWorker != null) {
        html.window.navigator.serviceWorker!.getRegistration().then((registration) {
          if (registration != null) {
            registration.update();
          }
        });
      }
    } catch (e) {
      print('Error checking for updates: $e');
    }
  }

  /// Listen for service worker update events
  void _listenForServiceWorkerUpdates() {
    try {
      if (html.window.navigator.serviceWorker != null) {
        // Listen for custom update event from index.html
        html.window.addEventListener('sw-update-available', (event) {
          print('Service worker update event received');
          _hasUpdate = true;
          if (!_updateAvailableController.isClosed) {
            _updateAvailableController.add(true);
          }
        });

        // REMOVED: Periodic checking - was causing errors
        // Timer.periodic(const Duration(seconds: 5), (_) {
        //   html.window.navigator.serviceWorker!.getRegistration().then((registration) {
        //     if (registration != null && registration.waiting != null) {
        //       print('Service worker waiting - update available');
        //       _hasUpdate = true;
        //       _updateAvailableController.add(true);
        //     }
        //   });
        // });
      }
    } catch (e) {
      print('Error listening for service worker updates: $e');
    }
  }

  /// Force update the app
  Future<void> forceUpdate() async {
    if (!kIsWeb) return;

    try {
      print('Forcing app update...');

      // Clear all caches
      await _clearAllCaches();

      // Unregister all service workers
      await _unregisterServiceWorkers();

      // Clear localStorage
      html.window.localStorage.clear();
      
      // Set version flag
      final version = DateTime.now().millisecondsSinceEpoch.toString();
      html.window.localStorage['app-version'] = version;
      html.window.localStorage['force-update'] = 'true';

      // Wait a bit for cleanup
      await Future.delayed(const Duration(milliseconds: 500));

      // Hard reload the page
      html.window.location.reload();
    } catch (e) {
      print('Error forcing update: $e');
      // Fallback to simple reload
      html.window.location.reload();
    }
  }

  /// Clear all caches
  Future<void> _clearAllCaches() async {
    try {
      final cacheNames = await html.window.caches!.keys();
      print('Clearing ${cacheNames.length} caches...');
      
      for (var cacheName in cacheNames) {
        await html.window.caches!.delete(cacheName);
        print('Deleted cache: $cacheName');
      }
    } catch (e) {
      print('Error clearing caches: $e');
    }
  }

  /// Unregister all service workers
  Future<void> _unregisterServiceWorkers() async {
    try {
      if (html.window.navigator.serviceWorker != null) {
        final registrations = await html.window.navigator.serviceWorker!.getRegistrations();
        print('Unregistering ${registrations.length} service workers...');
        
        for (var registration in registrations) {
          await registration.unregister();
          print('Unregistered service worker');
        }
      }
    } catch (e) {
      print('Error unregistering service workers: $e');
    }
  }

  /// Skip waiting and activate new service worker
  Future<void> skipWaitingAndActivate() async {
    if (!kIsWeb) return;

    try {
      if (html.window.navigator.serviceWorker != null) {
        final registration = await html.window.navigator.serviceWorker!.getRegistration();
        
        if (registration?.waiting != null) {
          print('Activating waiting service worker...');
          registration!.waiting!.postMessage({'type': 'SKIP_WAITING'});
          
          // Reload after activation
          await Future.delayed(const Duration(milliseconds: 500));
          html.window.location.reload();
        }
      }
    } catch (e) {
      print('Error activating service worker: $e');
    }
  }

  void dispose() {
    _checkTimer?.cancel();
    _updateAvailableController.close();
  }
}
