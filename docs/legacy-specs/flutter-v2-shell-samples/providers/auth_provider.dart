import 'dart:async';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../core/enums/user_role.dart';
import '../data/models/user/user_model.dart';

/// Auth state
class AuthState {
  final bool isLoggedIn;
  final bool isOnboarded;
  final bool isLoading;
  final UserRole userRole;
  final UserModel? user;
  final String? error;

  const AuthState({
    this.isLoggedIn = false,
    this.isOnboarded = false,
    this.isLoading = true,
    this.userRole = UserRole.guest,
    this.user,
    this.error,
  });

  AuthState copyWith({
    bool? isLoggedIn,
    bool? isOnboarded,
    bool? isLoading,
    UserRole? userRole,
    UserModel? user,
    String? error,
  }) {
    return AuthState(
      isLoggedIn: isLoggedIn ?? this.isLoggedIn,
      isOnboarded: isOnboarded ?? this.isOnboarded,
      isLoading: isLoading ?? this.isLoading,
      userRole: userRole ?? this.userRole,
      user: user ?? this.user,
      error: error,
    );
  }
}

/// Auth state notifier
class AuthStateNotifier extends StateNotifier<AuthState> {
  final FlutterSecureStorage _secureStorage;
  final SharedPreferences _prefs;
  
  final _controller = StreamController<AuthState>.broadcast();
  Stream<AuthState> get stream => _controller.stream;

  AuthStateNotifier(this._secureStorage, this._prefs) : super(const AuthState()) {
    _init();
  }

  static const _tokenKey = 'auth_token';
  static const _refreshTokenKey = 'refresh_token';
  static const _userRoleKey = 'user_role';
  static const _userIdKey = 'user_id';
  static const _onboardedKey = 'is_onboarded';

  Future<void> _init() async {
    try {
      final token = await _secureStorage.read(key: _tokenKey);
      final roleString = _prefs.getString(_userRoleKey);
      final isOnboarded = _prefs.getBool(_onboardedKey) ?? false;
      
      final userRole = UserRoleExtension.fromString(roleString);
      
      state = state.copyWith(
        isLoggedIn: token != null && token.isNotEmpty,
        isOnboarded: isOnboarded,
        isLoading: false,
        userRole: userRole,
      );
      
      _controller.add(state);
      
      // If logged in, fetch user profile
      if (state.isLoggedIn) {
        await _fetchUserProfile();
      }
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      _controller.add(state);
    }
  }

  Future<void> _fetchUserProfile() async {
    // TODO: Fetch user profile from API
  }

  /// Complete onboarding
  Future<void> completeOnboarding() async {
    await _prefs.setBool(_onboardedKey, true);
    state = state.copyWith(isOnboarded: true);
    _controller.add(state);
  }

  /// Login with phone and OTP
  Future<bool> loginWithOtp({
    required String phone,
    required String otp,
  }) async {
    try {
      state = state.copyWith(isLoading: true, error: null);
      
      // TODO: Call API to verify OTP and get tokens
      // final response = await _authApi.verifyOtp(phone, otp);
      
      // Simulated response
      await Future.delayed(const Duration(seconds: 1));
      
      // Save tokens
      await _secureStorage.write(key: _tokenKey, value: 'dummy_token');
      await _secureStorage.write(key: _refreshTokenKey, value: 'dummy_refresh');
      
      // For demo, assume patient role
      await _prefs.setString(_userRoleKey, 'patient');
      
      state = state.copyWith(
        isLoggedIn: true,
        isLoading: false,
        userRole: UserRole.patient,
      );
      _controller.add(state);
      
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      _controller.add(state);
      return false;
    }
  }

  /// Register new user
  Future<bool> register({
    required String phone,
    required String name,
    required UserRole role,
    String? email,
    Map<String, dynamic>? additionalData,
  }) async {
    try {
      state = state.copyWith(isLoading: true, error: null);
      
      // TODO: Call API to register
      await Future.delayed(const Duration(seconds: 1));
      
      // Save role
      await _prefs.setString(_userRoleKey, role.toApiString());
      
      state = state.copyWith(
        isLoading: false,
        userRole: role,
      );
      _controller.add(state);
      
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      _controller.add(state);
      return false;
    }
  }

  /// Send OTP to phone
  Future<bool> sendOtp(String phone) async {
    try {
      state = state.copyWith(isLoading: true, error: null);
      
      // TODO: Call API to send OTP
      await Future.delayed(const Duration(seconds: 1));
      
      state = state.copyWith(isLoading: false);
      return true;
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
      return false;
    }
  }

  /// Logout
  Future<void> logout() async {
    await _secureStorage.delete(key: _tokenKey);
    await _secureStorage.delete(key: _refreshTokenKey);
    await _prefs.remove(_userRoleKey);
    await _prefs.remove(_userIdKey);
    
    state = const AuthState(
      isLoggedIn: false,
      isOnboarded: true,
      isLoading: false,
      userRole: UserRole.guest,
    );
    _controller.add(state);
  }

  /// Update user role (for role switching if allowed)
  Future<void> updateRole(UserRole role) async {
    await _prefs.setString(_userRoleKey, role.toApiString());
    state = state.copyWith(userRole: role);
    _controller.add(state);
  }

  @override
  void dispose() {
    _controller.close();
    super.dispose();
  }
}

/// Providers
final secureStorageProvider = Provider<FlutterSecureStorage>((ref) {
  return const FlutterSecureStorage(
    aOptions: AndroidOptions(encryptedSharedPreferences: true),
    iOptions: IOSOptions(accessibility: KeychainAccessibility.first_unlock),
  );
});

final sharedPrefsProvider = Provider<SharedPreferences>((ref) {
  throw UnimplementedError('SharedPreferences not initialized');
});

final authStateProvider = StateNotifierProvider<AuthStateNotifier, AuthState>((ref) {
  final secureStorage = ref.watch(secureStorageProvider);
  final prefs = ref.watch(sharedPrefsProvider);
  return AuthStateNotifier(secureStorage, prefs);
});

/// Convenience providers
final isLoggedInProvider = Provider<bool>((ref) {
  return ref.watch(authStateProvider).isLoggedIn;
});

final currentUserRoleProvider = Provider<UserRole>((ref) {
  return ref.watch(authStateProvider).userRole;
});

final currentUserProvider = Provider<UserModel?>((ref) {
  return ref.watch(authStateProvider).user;
});
