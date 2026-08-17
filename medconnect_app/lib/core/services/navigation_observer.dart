import 'package:flutter/material.dart';
import 'app_logger.dart';

/// Navigation observer that logs all route changes
class AppNavigationObserver extends NavigatorObserver {
  final AppLogger _logger = AppLogger();
  String? _currentRoute;

  @override
  void didPush(Route<dynamic> route, Route<dynamic>? previousRoute) {
    super.didPush(route, previousRoute);
    _currentRoute = route.settings.name;
    
    _logger.logRoutePush(
      route.settings.name ?? 'unknown',
      screenClass: _extractScreenClass(route),
      params: _extractParams(route),
    );
  }

  @override
  void didPop(Route<dynamic> route, Route<dynamic>? previousRoute) {
    super.didPop(route, previousRoute);
    
    _logger.logRoutePop(
      route.settings.name,
      screenClass: _extractScreenClass(route),
    );
    
    _currentRoute = previousRoute?.settings.name;
  }

  @override
  void didRemove(Route<dynamic> route, Route<dynamic>? previousRoute) {
    super.didRemove(route, previousRoute);
    
    _logger.logEvent(
      className: 'AppNavigationObserver',
      event: 'Route Removed',
      detail: route.settings.name ?? 'unknown',
    );
  }

  @override
  void didReplace({Route<dynamic>? newRoute, Route<dynamic>? oldRoute}) {
    super.didReplace(newRoute: newRoute, oldRoute: oldRoute);
    
    _logger.logRouteReplace(
      oldRoute?.settings.name ?? 'unknown',
      newRoute?.settings.name ?? 'unknown',
      screenClass: newRoute != null ? _extractScreenClass(newRoute) : null,
    );
    
    _currentRoute = newRoute?.settings.name;
  }

  String? _extractScreenClass(Route<dynamic> route) {
    // Try to get the widget type from the route
    if (route is MaterialPageRoute) {
      // The builder creates the widget, we can try to infer from route name
      return _routeNameToScreenClass(route.settings.name);
    }
    return null;
  }

  Map<String, dynamic>? _extractParams(Route<dynamic> route) {
    final args = route.settings.arguments;
    if (args != null && args is Map<String, dynamic>) {
      return args;
    }
    // Try to extract path parameters from route name
    final name = route.settings.name;
    if (name != null && name.contains('/')) {
      final params = <String, dynamic>{};
      // Extract IDs from paths like /prescription/123
      final parts = name.split('/');
      for (int i = 0; i < parts.length; i++) {
        if (parts[i].isNotEmpty && _isId(parts[i])) {
          params['pathParam_$i'] = parts[i];
        }
      }
      if (params.isNotEmpty) return params;
    }
    return null;
  }

  bool _isId(String value) {
    // Check if it looks like an ID (numeric or UUID)
    return RegExp(r'^\d+$').hasMatch(value) ||
           RegExp(r'^[0-9a-fA-F]{24}$').hasMatch(value) || // MongoDB ObjectId
           RegExp(r'^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$').hasMatch(value); // UUID
  }

  String? _routeNameToScreenClass(String? routeName) {
    if (routeName == null) return null;
    
    // Map common routes to screen classes
    final routeMap = {
      '/': 'SplashScreen',
      '/login': 'LoginScreen',
      '/dashboard': 'DashboardScreen',
      '/doctor-dashboard': 'DoctorDashboardScreen',
      '/pharmacy-dashboard': 'PharmacyDashboardScreen',
      '/lab-dashboard': 'LabDashboardScreen',
      '/patient-dashboard': 'PatientDashboardScreen',
      '/create-patient': 'CreatePatientScreen',
      '/select-patient': 'SelectPatientScreen',
      '/patient-list': 'PatientListScreen',
      '/prescription-scan': 'PrescriptionScanScreen',
      '/doctor-prescription-scan': 'DoctorPrescriptionScanScreen',
      '/pharmacy-prescription-list': 'PharmacyPrescriptionListScreen',
      '/consultation-capture': 'ConsultationCaptureScreen',
      '/enhanced-consultation': 'EnhancedConsultationCaptureScreen',
      '/provider-scan': 'ProviderScanScreen',
      '/patient-scan': 'PatientScanScreen',
    };

    // Check exact match first
    if (routeMap.containsKey(routeName)) {
      return routeMap[routeName];
    }

    // Check prefix matches for parameterized routes
    for (final entry in routeMap.entries) {
      if (routeName.startsWith(entry.key) && routeName != entry.key) {
        return entry.value;
      }
    }

    // Handle dynamic routes
    if (routeName.startsWith('/consultation/')) return 'ConsultationDetailScreen';
    if (routeName.startsWith('/prescription/')) return 'ScannedPrescriptionViewScreen';
    if (routeName.startsWith('/doctor-prescription-view/')) return 'DoctorPrescriptionViewScreen';
    if (routeName.startsWith('/diagnosis-suggestions/')) return 'DiagnosisSuggestionsScreen';
    if (routeName.startsWith('/diagnosis-comparison/')) return 'DiagnosisComparisonScreen';
    if (routeName.startsWith('/medicine-info/')) return 'MedicineInfoScreen';
    if (routeName.startsWith('/medicine-chat/')) return 'MedicineChatScreen';
    if (routeName.startsWith('/enhanced-medicine/')) return 'EnhancedMedicineDetailScreen';

    return null;
  }

  String? get currentRoute => _currentRoute;
}

/// Global navigation observer instance
final appNavigationObserver = AppNavigationObserver();
