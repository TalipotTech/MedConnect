import 'dart:async';

/// Non-web stand-in for the web-only PwaUpdateService (see pwa_update_service_web.dart).
/// Native apps update through the store / a reinstalled APK, so every call is a no-op.
class PwaUpdateService {
  static final PwaUpdateService _instance = PwaUpdateService._internal();
  factory PwaUpdateService() => _instance;
  PwaUpdateService._internal();

  final _updateAvailableController = StreamController<bool>.broadcast();
  Stream<bool> get updateAvailable => _updateAvailableController.stream;

  bool get hasUpdate => false;

  void initialize() {}

  void checkForUpdates() {}

  Future<void> forceUpdate() async {}

  Future<void> skipWaitingAndActivate() async {}

  void dispose() {
    _updateAvailableController.close();
  }
}
