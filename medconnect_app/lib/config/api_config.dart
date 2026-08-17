import 'package:flutter/foundation.dart' show kIsWeb, kReleaseMode;

class ApiConfig {
  // Base URL - Automatically detects environment
  // Production (web release): https://api.suhamai.com/api
  // Development: http://localhost:5000/api
  static String get baseUrl {
    // In release mode on web, use production URL
    if (kIsWeb && kReleaseMode) {
      return 'https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com/api'; //'https://api.suhamai.com/api';
    }
    // Development (local)
    return 'http://localhost:5000/api';
  }
  
  // Endpoints
  static const String auth = '/auth';
  static const String patients = '/patients';
  static const String consultations = '/consultations';
  static const String prescriptions = '/prescriptions';
  
  // Timeouts
  static const Duration connectTimeout = Duration(seconds: 30);
  static const Duration receiveTimeout = Duration(seconds: 30);
  static const Duration sendTimeout = Duration(seconds: 60); // Longer for image uploads
}
