// PWA update helpers exist only on the web (they use dart:html). Mobile builds get a
// no-op stub with the same API so the shared widgets compile for Android/iOS too.
// (Before this split, `flutter build apk` failed: dart:html is not available on Android.)
export 'pwa_update_service_stub.dart'
    if (dart.library.html) 'pwa_update_service_web.dart';
