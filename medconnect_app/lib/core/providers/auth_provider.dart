import 'package:dio/dio.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/user_model.dart';
import '../../data/repositories/auth_repository.dart';

// Auth Repository Provider
final authRepositoryProvider = Provider<AuthRepository>((ref) {
  return AuthRepository();
});

// Auth State Provider
final authStateProvider = StateNotifierProvider<AuthNotifier, AuthState>((ref) {
  return AuthNotifier(ref.read(authRepositoryProvider));
});

// Convenience provider to access current auth state
final authProvider = Provider<AuthState?>((ref) {
  return ref.watch(authStateProvider);
});

// Auth State
class AuthState {
  final bool isAuthenticated;
  final bool isLoading;
  final UserModel? user;
  final String? error;

  AuthState({
    this.isAuthenticated = false,
    this.isLoading = false,
    this.user,
    this.error,
  });

  AuthState copyWith({
    bool? isAuthenticated,
    bool? isLoading,
    UserModel? user,
    String? error,
  }) {
    return AuthState(
      isAuthenticated: isAuthenticated ?? this.isAuthenticated,
      isLoading: isLoading ?? this.isLoading,
      user: user ?? this.user,
      error: error,
    );
  }
}

// Auth Notifier
class AuthNotifier extends StateNotifier<AuthState> {
  final AuthRepository _authRepository;

  Future<UserModel?>? _restoring;

  AuthNotifier(this._authRepository) : super(AuthState()) {
    restoreSession();
  }

  /// Restores the signed-in user from a stored token via GET /auth/profile
  /// (the token survives an app restart / browser reload, the state does not).
  /// Returns the user, or null when signed out. A 401 (after the ApiClient's
  /// refresh attempt) clears the stored tokens; other failures (offline) keep them.
  Future<UserModel?> restoreSession() {
    if (state.isAuthenticated && state.user != null) {
      return Future.value(state.user);
    }
    return _restoring ??= _restore().whenComplete(() => _restoring = null);
  }

  Future<UserModel?> _restore() async {
    if (!await _authRepository.isLoggedIn()) {
      if (state.isAuthenticated) state = AuthState();
      return null;
    }
    state = state.copyWith(isLoading: true, error: null);
    try {
      final user = await _authRepository.getCurrentUser();
      state = AuthState(isAuthenticated: true, user: user);
      return user;
    } on DioException catch (e) {
      if (e.response?.statusCode == 401) {
        await _authRepository.clearLocalSession();
        state = AuthState();
      } else {
        state = state.copyWith(isLoading: false);
      }
      return null;
    } catch (_) {
      state = state.copyWith(isLoading: false);
      return null;
    }
  }

  Future<bool> login(String phone, String password) async {
    state = state.copyWith(isLoading: true, error: null);
    
    try {
      final tokenModel = await _authRepository.login(phone, password);
      state = state.copyWith(
        isAuthenticated: true,
        isLoading: false,
        user: tokenModel.user,
      );
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      return false;
    }
  }

  Future<bool> register({
    required String phone,
    required String password,
    required String fullName,
    String? email,
  }) async {
    state = state.copyWith(isLoading: true, error: null);
    
    try {
      await _authRepository.register(
        phone: phone,
        password: password,
        role: 'doctor',
        fullName: fullName,
        email: email,
      );
      // Auto-login after registration
      return await login(phone, password);
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      return false;
    }
  }

  Future<void> logout() async {
    await _authRepository.logout();
    state = AuthState();
  }
}
