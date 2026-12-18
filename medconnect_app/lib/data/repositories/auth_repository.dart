import '../../core/network/api_client.dart';
import '../../core/constants/api_constants.dart';
import '../models/user_model.dart';

class AuthRepository {
  final ApiClient _apiClient = ApiClient();

  Future<TokenModel> login(String phone, String password) async {
    try {
      final response = await _apiClient.post(
        ApiConstants.login,
        data: {
          'phone': phone,
          'password': password,
        },
      );

      final tokenModel = TokenModel.fromJson(response.data);
      
      // Save tokens
      await _apiClient.saveAuthTokens(
        tokenModel.accessToken,
        tokenModel.refreshToken,
      );

      return tokenModel;
    } catch (e) {
      rethrow;
    }
  }

  Future<void> register({
    required String phone,
    required String password,
    required String role,
    required String fullName,
    String? email,
  }) async {
    try {
      await _apiClient.post(
        ApiConstants.register,
        data: {
          'phone': phone,
          'password': password,
          'role': role,
          'full_name': fullName,
          if (email != null) 'email': email,
        },
      );
    } catch (e) {
      rethrow;
    }
  }

  Future<UserModel> getCurrentUser() async {
    try {
      final response = await _apiClient.get(ApiConstants.profile); // Changed from 'me' to 'profile'
      return UserModel.fromJson(response.data);
    } catch (e) {
      rethrow;
    }
  }

  Future<void> logout() async {
    try {
      // Try to call the logout API endpoint (bounded, so a slow/offline
      // network can't hold the user on a protected screen)
      await _apiClient
          .post(ApiConstants.logout)
          .timeout(const Duration(seconds: 5));
    } catch (e) {
      // If API endpoint doesn't exist (404) or any other error, 
      // we still want to clear local tokens
      print('Logout API call failed (expected if endpoint not implemented): $e');
    } finally {
      // Always clear tokens locally regardless of API response
      await _apiClient.clearAuthTokens();
    }
  }

  /// Clears stored tokens without calling the API (e.g. the session was rejected).
  Future<void> clearLocalSession() => _apiClient.clearAuthTokens();

  Future<bool> isLoggedIn() async {
    final token = await _apiClient.getAccessToken();
    return token != null;
  }
}
