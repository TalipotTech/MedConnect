import 'package:dio/dio.dart';

/// A message fit to show a user for a failed API call.
///
/// The API sends a plain message (with an ERR- reference when the failure was logged for admins)
/// in `error` or `message`; that is shown as-is. Network problems get a short explanation, and
/// anything else falls back to [fallback] rather than a stack of exception text.
String friendlyApiError(Object error, {String fallback = 'Something went wrong. Please try again.'}) {
  if (error is DioException) {
    final data = error.response?.data;
    if (data is Map) {
      for (final key in const ['error', 'message']) {
        final value = data[key];
        if (value is String && value.trim().isNotEmpty) return value;
      }
    }
    switch (error.type) {
      case DioExceptionType.connectionTimeout:
      case DioExceptionType.sendTimeout:
      case DioExceptionType.receiveTimeout:
        return 'The server took too long to answer. Please try again.';
      case DioExceptionType.connectionError:
        return "Can't reach the server. Check your internet connection and try again.";
      default:
        break;
    }
  }
  return fallback;
}
