import 'package:flutter/foundation.dart' show kIsWeb, kReleaseMode;

class ApiConstants {
  /// Per-build API base URL (Phase 4.6), e.g.
  ///   flutter build web --release --dart-define=API_BASE_URL=https://<host>/api
  ///   flutter build apk --release --dart-define=API_BASE_URL=https://<host>/api
  /// Empty when not passed → the legacy defaults below apply.
  static const String _apiBaseUrlOverride = String.fromEnvironment('API_BASE_URL');

  // Base URL resolution:
  // 1. --dart-define=API_BASE_URL (all deployed builds: Vercel web, Android pilot APK)
  // 2. Legacy fallbacks (unchanged): web release → old App Engine host (dead since
  //    the GCP shutdown); everything else → local API. Android Emulator: 10.0.2.2:5000
  static String get baseUrl {
    if (_apiBaseUrlOverride.isNotEmpty) {
      return _apiBaseUrlOverride.endsWith('/')
          ? _apiBaseUrlOverride.substring(0, _apiBaseUrlOverride.length - 1)
          : _apiBaseUrlOverride;
    }
    // In release mode on web, use production URL
    if (kIsWeb && kReleaseMode) {
      return 'https://suhamai-api-dot-booming-being-472504-s5.el.r.appspot.com/api'; //'https://api.suhamai.com/api';

    }
    // Development (local)
    return 'http://127.0.0.1:5000/api';
  }

  /// API origin without the trailing /api, e.g. http://127.0.0.1:5000.
  /// Strips only the SUFFIX: a host that starts with "api" (Railway's
  /// https://api-production-….up.railway.app, a future api.suhamai.com) must
  /// survive — replaceAll('/api', '') turned it into "https:/-production-…".
  static String get apiOrigin {
    final url = baseUrl;
    return url.endsWith('/api') ? url.substring(0, url.length - 4) : url;
  }

  /// Resolves a stored media URL for Image.network: since Phase 4 the backend
  /// stores RELATIVE proxy paths (/api/images/file/...); older records hold
  /// absolute URLs, which pass through unchanged.
  static String resolveMediaUrl(String url) {
    if (url.startsWith('http://') || url.startsWith('https://')) return url;
    return url.startsWith('/') ? '$apiOrigin$url' : '$apiOrigin/$url';
  }

  // Auth Endpoints
  static const String login = '/auth/login';
  static const String register = '/auth/register';
  static const String logout = '/auth/logout';
  static const String profile = '/auth/profile'; // Changed from 'me' to 'profile'
  
  // Patient Endpoints
  static const String patients = '/patients';
  static const String patientSearch = '/patients/search';
  static String patientById(int id) => '/patients/$id';
  static const String patientLookup = '/patients/lookup';
  static String patientConsultations(int patientId) => '/patients/$patientId/consultations';
  
  // Consultation Endpoints
  static const String consultations = '/consultations';
  static String consultationById(int id) => '/consultations/$id';
  static String consultationStats(int doctorId) => '/consultations/stats/doctor/$doctorId';
  static const String consultationSearch = '/consultations/search';
  
  // Prescription Endpoints (v1 API)
  static const String scanPrescription = '/v1/prescription-scans/scan';
  static const String sharePrescription = '/v1/prescription-scans/share';
  static String prescriptionById(int id) => '/v1/prescription-scans/$id';
  static String prescriptionByMongoId(String mongoId) => '/v1/prescription-scans/$mongoId';
  static String prescriptionRescans(String mongoId) => '/v1/prescription-scans/$mongoId/rescans';
  static String patientPrescriptions(int patientId) => '/v1/prescription-scans/patient/$patientId';
  static String providerPrescriptions(String providerId) => '/v1/prescription-scans/provider/$providerId';
  static String medicineInfo(String medicineName) => '/v1/prescription-scans/medicine/$medicineName';
  static const String chatWithAi = '/v1/prescription-scans/chat';
  
  // Lab Result Endpoints (v1 API)
  static const String scanLabResult = '/v1/lab-results/scan';
  static String labResultById(int id) => '/v1/lab-results/$id';
  static String patientLabResults(int patientId) => '/v1/patients/$patientId/lab-results';
  
  // Patient Search Endpoint (v1 API)
  static const String patientSearchV1 = '/v1/patients/search';
  static const String createPatientV1 = '/v1/patients';
  
  // Pharmacy Endpoints (basic endpoints available)
  static const String pharmacies = '/pharmacies';
  static const String pharmacySearch = '/pharmacies/search';
  static String pharmacyById(int id) => '/pharmacies/$id';
  
  // Timeouts
  static const Duration connectTimeout = Duration(minutes: 2); // Increased for MongoDB queries
  static const Duration receiveTimeout = Duration(minutes: 3); // Increased for OCR processing
  static const Duration sendTimeout = Duration(minutes: 2);
  
  // Special timeout for file uploads with OCR processing
  static const Duration fileUploadTimeout = Duration(minutes: 5);
}
