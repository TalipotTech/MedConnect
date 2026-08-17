import 'package:flutter/material.dart';
import 'app_logger.dart';

/// Mixin that provides easy event logging for StatefulWidgets
/// 
/// Usage:
/// ```dart
/// class _MyScreenState extends State<MyScreen> with EventLoggingMixin {
///   @override
///   String get logClassName => 'MyScreen';
/// 
///   void _onButtonPressed() {
///     logButtonTap('Submit Button');
///     // ... rest of handler
///   }
/// }
/// ```
mixin EventLoggingMixin<T extends StatefulWidget> on State<T> {
  final AppLogger _eventLogger = AppLogger();
  
  /// Override this to provide the class name for logging
  String get logClassName => widget.runtimeType.toString();
  
  /// Log widget lifecycle - initState
  @override
  void initState() {
    super.initState();
    _eventLogger.logLifecycle(logClassName, 'initState');
  }
  
  /// Log widget lifecycle - dispose
  @override
  void dispose() {
    _eventLogger.logLifecycle(logClassName, 'dispose');
    super.dispose();
  }
  
  /// Log widget lifecycle - didChangeDependencies
  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _eventLogger.logLifecycle(logClassName, 'didChangeDependencies');
  }
  
  /// Log a button tap event
  void logButtonTap(String buttonName, {Map<String, dynamic>? data}) {
    _eventLogger.logButtonTap(logClassName, buttonName, data: data);
  }
  
  /// Log a form submission event
  void logFormSubmit(String formName, {bool success = true, String? error}) {
    _eventLogger.logFormSubmit(logClassName, formName, success: success, error: error);
  }
  
  /// Log a state change event
  void logStateChange(String stateName, dynamic oldValue, dynamic newValue) {
    _eventLogger.logStateChange(logClassName, stateName, oldValue, newValue);
  }
  
  /// Log a generic event
  void logEvent(String event, {String? detail, Map<String, dynamic>? data}) {
    _eventLogger.logEvent(
      className: logClassName,
      event: event,
      detail: detail,
      data: data,
    );
  }
  
  /// Log navigation from this screen
  void logNavigateTo(String destination, {Map<String, dynamic>? params}) {
    _eventLogger.logNavigation(
      from: logClassName,
      to: destination,
      params: params,
    );
  }
}

/// Extension on BuildContext for easy logging access
extension LoggingContextExtension on BuildContext {
  /// Get the app logger instance
  AppLogger get logger => AppLogger();
  
  /// Log an event quickly
  void logEvent(String className, String event, {String? detail, Map<String, dynamic>? data}) {
    AppLogger().logEvent(className: className, event: event, detail: detail, data: data);
  }
}

/// Helper class for logging in StatelessWidgets
class WidgetLogger {
  final String className;
  final AppLogger _logger = AppLogger();
  
  WidgetLogger(this.className);
  
  void logButtonTap(String buttonName, {Map<String, dynamic>? data}) {
    _logger.logButtonTap(className, buttonName, data: data);
  }
  
  void logEvent(String event, {String? detail, Map<String, dynamic>? data}) {
    _logger.logEvent(className: className, event: event, detail: detail, data: data);
  }
  
  void logBuild() {
    _logger.logLifecycle(className, 'build');
  }
}
