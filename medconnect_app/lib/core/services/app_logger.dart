import 'package:flutter/foundation.dart';
import 'package:logger/logger.dart';

/// Centralized logging service for the MedConnect app
/// Provides colored terminal output for routes, events, and API calls
class AppLogger {
  static final AppLogger _instance = AppLogger._internal();
  factory AppLogger() => _instance;

  late final Logger _logger;

  AppLogger._internal() {
    _logger = Logger(
      printer: PrettyPrinter(
        methodCount: 0,
        errorMethodCount: 5,
        lineLength: 80,
        colors: true,
        printEmojis: true,
        dateTimeFormat: DateTimeFormat.onlyTimeAndSinceStart,
      ),
      level: kDebugMode ? Level.trace : Level.warning,
    );
  }

  // ============================================================================
  // NAVIGATION LOGGING
  // ============================================================================

  /// Log route navigation
  void logNavigation({
    required String from,
    required String to,
    String? screenClass,
    Map<String, dynamic>? params,
  }) {
    final buffer = StringBuffer();
    buffer.writeln('🧭 NAVIGATION');
    buffer.writeln('├─ From: $from');
    buffer.writeln('├─ To: $to');
    if (screenClass != null) {
      buffer.writeln('├─ Screen: $screenClass');
    }
    if (params != null && params.isNotEmpty) {
      buffer.writeln('├─ Params: $params');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.i(buffer.toString());
  }

  /// Log route push
  void logRoutePush(String route, {String? screenClass, Map<String, dynamic>? params}) {
    final buffer = StringBuffer();
    buffer.writeln('➡️ ROUTE PUSH');
    buffer.writeln('├─ Route: $route');
    if (screenClass != null) {
      buffer.writeln('├─ Screen: $screenClass');
    }
    if (params != null && params.isNotEmpty) {
      buffer.writeln('├─ Params: $params');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.i(buffer.toString());
  }

  /// Log route pop
  void logRoutePop(String? route, {String? screenClass}) {
    final buffer = StringBuffer();
    buffer.writeln('⬅️ ROUTE POP');
    buffer.writeln('├─ Route: ${route ?? "unknown"}');
    if (screenClass != null) {
      buffer.writeln('├─ Screen: $screenClass');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.i(buffer.toString());
  }

  /// Log route replace
  void logRouteReplace(String oldRoute, String newRoute, {String? screenClass}) {
    final buffer = StringBuffer();
    buffer.writeln('🔄 ROUTE REPLACE');
    buffer.writeln('├─ Old: $oldRoute');
    buffer.writeln('├─ New: $newRoute');
    if (screenClass != null) {
      buffer.writeln('├─ Screen: $screenClass');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.i(buffer.toString());
  }

  // ============================================================================
  // EVENT LOGGING
  // ============================================================================

  /// Log user interaction events
  void logEvent({
    required String className,
    required String event,
    String? detail,
    Map<String, dynamic>? data,
  }) {
    final buffer = StringBuffer();
    buffer.writeln('🎯 EVENT');
    buffer.writeln('├─ Class: $className');
    buffer.writeln('├─ Event: $event');
    if (detail != null) {
      buffer.writeln('├─ Detail: $detail');
    }
    if (data != null && data.isNotEmpty) {
      buffer.writeln('├─ Data: $data');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.d(buffer.toString());
  }

  /// Log button tap events
  void logButtonTap(String className, String buttonName, {Map<String, dynamic>? data}) {
    logEvent(
      className: className,
      event: 'Button Tap',
      detail: buttonName,
      data: data,
    );
  }

  /// Log form submission events
  void logFormSubmit(String className, String formName, {bool success = true, String? error}) {
    logEvent(
      className: className,
      event: 'Form Submit',
      detail: formName,
      data: {'success': success, if (error != null) 'error': error},
    );
  }

  /// Log state change events
  void logStateChange(String className, String stateName, dynamic oldValue, dynamic newValue) {
    logEvent(
      className: className,
      event: 'State Change',
      detail: stateName,
      data: {'old': oldValue.toString(), 'new': newValue.toString()},
    );
  }

  /// Log lifecycle events
  void logLifecycle(String className, String lifecycle) {
    final buffer = StringBuffer();
    buffer.writeln('🔄 LIFECYCLE');
    buffer.writeln('├─ Class: $className');
    buffer.writeln('├─ Event: $lifecycle');
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.t(buffer.toString());
  }

  // ============================================================================
  // API LOGGING
  // ============================================================================

  /// Log API request
  void logApiRequest({
    required String method,
    required String path,
    Map<String, dynamic>? headers,
    dynamic data,
    Map<String, dynamic>? queryParams,
  }) {
    final buffer = StringBuffer();
    buffer.writeln('📤 API REQUEST');
    buffer.writeln('├─ Method: $method');
    buffer.writeln('├─ Path: $path');
    if (queryParams != null && queryParams.isNotEmpty) {
      buffer.writeln('├─ Query: $queryParams');
    }
    if (headers != null) {
      // Don't log full auth token for security
      final safeHeaders = Map<String, dynamic>.from(headers);
      if (safeHeaders.containsKey('Authorization')) {
        final auth = safeHeaders['Authorization'] as String?;
        if (auth != null && auth.length > 20) {
          safeHeaders['Authorization'] = '${auth.substring(0, 20)}...';
        }
      }
      buffer.writeln('├─ Headers: $safeHeaders');
    }
    if (data != null) {
      final dataStr = data.toString();
      buffer.writeln('├─ Body: ${dataStr.length > 500 ? '${dataStr.substring(0, 500)}...' : dataStr}');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.i(buffer.toString());
  }

  /// Log API response
  void logApiResponse({
    required int? statusCode,
    required String path,
    dynamic data,
    int? durationMs,
  }) {
    final buffer = StringBuffer();
    final emoji = (statusCode != null && statusCode >= 200 && statusCode < 300) ? '📥' : '⚠️';
    buffer.writeln('$emoji API RESPONSE');
    buffer.writeln('├─ Status: $statusCode');
    buffer.writeln('├─ Path: $path');
    if (durationMs != null) {
      buffer.writeln('├─ Duration: ${durationMs}ms');
    }
    if (data != null) {
      final dataStr = data.toString();
      buffer.writeln('├─ Data: ${dataStr.length > 500 ? '${dataStr.substring(0, 500)}...' : dataStr}');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    if (statusCode != null && statusCode >= 200 && statusCode < 300) {
      _logger.i(buffer.toString());
    } else {
      _logger.w(buffer.toString());
    }
  }

  /// Log API error
  void logApiError({
    required String method,
    required String path,
    int? statusCode,
    String? message,
    dynamic responseData,
  }) {
    final buffer = StringBuffer();
    buffer.writeln('❌ API ERROR');
    buffer.writeln('├─ Method: $method');
    buffer.writeln('├─ Path: $path');
    buffer.writeln('├─ Status: ${statusCode ?? "unknown"}');
    if (message != null) {
      buffer.writeln('├─ Message: $message');
    }
    if (responseData != null) {
      buffer.writeln('├─ Response: $responseData');
    }
    buffer.write('└─ Time: ${DateTime.now().toIso8601String()}');
    
    _logger.e(buffer.toString());
  }

  // ============================================================================
  // GENERAL LOGGING
  // ============================================================================

  void trace(String message) => _logger.t(message);
  void debug(String message) => _logger.d(message);
  void info(String message) => _logger.i(message);
  void warning(String message) => _logger.w(message);
  void error(String message, [dynamic error, StackTrace? stackTrace]) => 
      _logger.e(message, error: error, stackTrace: stackTrace);
}

/// Global logger instance for easy access
final appLogger = AppLogger();
