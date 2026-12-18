import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:image_picker/image_picker.dart';
import '../constants/api_constants.dart';
import '../services/app_logger.dart';

class ApiClient {
  late final Dio _dio;
  final FlutterSecureStorage _storage = const FlutterSecureStorage();
  final AppLogger _appLogger = AppLogger();
  final Map<String, DateTime> _requestTimestamps = {};

  static final ApiClient _instance = ApiClient._internal();
  factory ApiClient() => _instance;

  ApiClient._internal() {
    _dio = Dio(
      BaseOptions(
        baseUrl: ApiConstants.baseUrl,
        connectTimeout: ApiConstants.connectTimeout,
        receiveTimeout: ApiConstants.receiveTimeout,
        sendTimeout: ApiConstants.sendTimeout,
        headers: {
          'Content-Type': 'application/json',
          'Accept': 'application/json',
        },
      ),
    );

    // Add interceptors
    _dio.interceptors.add(
      InterceptorsWrapper(
        onRequest: _onRequest,
        onResponse: _onResponse,
        onError: _onError,
      ),
    );
  }

  Future<void> _onRequest(
    RequestOptions options,
    RequestInterceptorHandler handler,
  ) async {
    // Store request start time for duration calculation
    _requestTimestamps[options.path] = DateTime.now();
    
    // Add auth token if available
    final token = await _readSecure('access_token');
    if (token != null) {
      options.headers['Authorization'] = 'Bearer $token';
    }

    _appLogger.logApiRequest(
      method: options.method,
      path: options.path,
      headers: options.headers,
      data: options.data,
      queryParams: options.queryParameters,
    );

    handler.next(options);
  }

  void _onResponse(
    Response response,
    ResponseInterceptorHandler handler,
  ) {
    // Calculate request duration
    int? durationMs;
    final startTime = _requestTimestamps.remove(response.requestOptions.path);
    if (startTime != null) {
      durationMs = DateTime.now().difference(startTime).inMilliseconds;
    }
    
    _appLogger.logApiResponse(
      statusCode: response.statusCode,
      path: response.requestOptions.path,
      data: response.data,
      durationMs: durationMs,
    );
    
    handler.next(response);
  }

  Future<void> _onError(
    DioException err,
    ErrorInterceptorHandler handler,
  ) async {
    // Remove timestamp for failed request
    _requestTimestamps.remove(err.requestOptions.path);
    
    // Silently ignore 404 for logout endpoint (API not implemented yet)
    if (err.response?.statusCode == 404 && 
        err.requestOptions.path.contains('/auth/logout')) {
      _appLogger.debug('Logout endpoint not implemented on server (expected) - handling locally');
      return handler.next(err);
    }

    _appLogger.logApiError(
      method: err.requestOptions.method,
      path: err.requestOptions.path,
      statusCode: err.response?.statusCode,
      message: err.message,
      responseData: err.response?.data,
    );

    // Handle token expiration - but don't retry if this IS the refresh endpoint
    if (err.response?.statusCode == 401 && 
        !err.requestOptions.path.contains('/auth/refresh')) {
      // Try to refresh token
      final refreshSuccess = await _refreshToken();
      if (refreshSuccess) {
        // Retry the failed request
        try {
          final response = await _dio.request(
            err.requestOptions.path,
            data: err.requestOptions.data,
            queryParameters: err.requestOptions.queryParameters,
            options: Options(
              method: err.requestOptions.method,
              headers: err.requestOptions.headers,
            ),
          );
          return handler.resolve(response);
        } catch (e) {
          return handler.next(err);
        }
      }
    }

    handler.next(err);
  }

  Future<bool> _refreshToken() async {
    try {
      final refreshToken = await _readSecure('refresh_token');
      if (refreshToken == null) {
        _appLogger.debug('No refresh token available - session expired');
        await _clearTokensAndLogout();
        return false;
      }

      _appLogger.debug('Attempting to refresh token...');
      
      final response = await _dio.post(
        '/auth/refresh',
        data: {'refreshToken': refreshToken},
      );

      if (response.statusCode == 200) {
        final newAccessToken = response.data['accessToken'];
        final newRefreshToken = response.data['refreshToken'];

        await _storage.write(key: 'access_token', value: newAccessToken);
        await _storage.write(key: 'refresh_token', value: newRefreshToken);

        _appLogger.info('Token refreshed successfully');
        return true;
      }
      await _clearTokensAndLogout();
      return false;
    } on DioException catch (e) {
      if (e.response?.statusCode == 401) {
        _appLogger.warning('Refresh token expired or invalid - clearing session');
      } else {
        _appLogger.error('Token refresh failed: ${e.message}');
      }
      await _clearTokensAndLogout();
      return false;
    } catch (e) {
      _appLogger.error('Token refresh failed: $e');
      await _clearTokensAndLogout();
      return false;
    }
  }

  Future<void> _clearTokensAndLogout() async {
    // Clear tokens on refresh failure
    await _storage.delete(key: 'access_token');
    await _storage.delete(key: 'refresh_token');
    await _storage.delete(key: 'user_data');
    _appLogger.warning('Session expired - tokens cleared');
  }

  // GET request
  Future<Response> get(
    String path, {
    Map<String, dynamic>? queryParameters,
    Options? options,
  }) async {
    try {
      return await _dio.get(
        path,
        queryParameters: queryParameters,
        options: options,
      );
    } catch (e) {
      rethrow;
    }
  }

  // POST request
  Future<Response> post(
    String path, {
    dynamic data,
    Map<String, dynamic>? queryParameters,
    Options? options,
  }) async {
    try {
      return await _dio.post(
        path,
        data: data,
        queryParameters: queryParameters,
        options: options,
      );
    } catch (e) {
      rethrow;
    }
  }

  // PUT request
  Future<Response> put(
    String path, {
    dynamic data,
    Map<String, dynamic>? queryParameters,
    Options? options,
  }) async {
    try {
      return await _dio.put(
        path,
        data: data,
        queryParameters: queryParameters,
        options: options,
      );
    } catch (e) {
      rethrow;
    }
  }

  // DELETE request
  Future<Response> delete(
    String path, {
    dynamic data,
    Map<String, dynamic>? queryParameters,
    Options? options,
  }) async {
    try {
      return await _dio.delete(
        path,
        data: data,
        queryParameters: queryParameters,
        options: options,
      );
    } catch (e) {
      rethrow;
    }
  }

  // Upload file (supports both web and mobile)
  Future<Response> uploadFile(
    String path,
    XFile file,
    String fileKey, {
    Map<String, dynamic>? data,
    ProgressCallback? onSendProgress,
  }) async {
    try {
      MultipartFile multipartFile;
      
      if (kIsWeb) {
        // On web, use bytes
        final bytes = await file.readAsBytes();
        multipartFile = MultipartFile.fromBytes(
          bytes,
          filename: file.name,
        );
      } else {
        // On mobile, use file path
        multipartFile = await MultipartFile.fromFile(
          file.path,
          filename: file.name,
        );
      }

      final formData = FormData.fromMap({
        fileKey: multipartFile,
        ...?data,
      });

      // Use extended timeout for file uploads (OCR processing can take time)
      return await _dio.post(
        path,
        data: formData,
        onSendProgress: onSendProgress,
        options: Options(
          receiveTimeout: ApiConstants.fileUploadTimeout,
          sendTimeout: ApiConstants.fileUploadTimeout,
        ),
      );
    } catch (e) {
      rethrow;
    }
  }

  // Save auth tokens
  Future<void> saveAuthTokens(String accessToken, String refreshToken) async {
    await _storage.write(key: 'access_token', value: accessToken);
    await _storage.write(key: 'refresh_token', value: refreshToken);
  }

  // Clear auth tokens
  Future<void> clearAuthTokens() async {
    await _storage.delete(key: 'access_token');
    await _storage.delete(key: 'refresh_token');
  }

  // Get access token
  Future<String?> getAccessToken() => _readSecure('access_token');

  /// Reads a secure-storage key without ever throwing or hanging. After an
  /// uninstall/reinstall, Android can restore the old encrypted values from
  /// backup without the Keystore key that decrypts them: the read then fails
  /// (or never completes), which used to stall the startup redirect on a black
  /// screen. Unreadable storage is wiped and treated as signed out.
  Future<String?> _readSecure(String key) async {
    try {
      return await _storage.read(key: key).timeout(const Duration(seconds: 5));
    } catch (e) {
      _appLogger.warning('Secure storage unreadable ($e) - clearing it');
      try {
        await _storage.deleteAll().timeout(const Duration(seconds: 5));
      } catch (_) {}
      return null;
    }
  }
}
