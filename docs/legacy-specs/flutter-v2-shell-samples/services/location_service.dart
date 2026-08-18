import 'dart:async';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:geocoding/geocoding.dart';

import '../data/models/location/nearby_provider_model.dart';

/// Location Service - Handles GPS and nearby provider search
class LocationService {
  Position? _currentPosition;
  String? _currentAddress;
  String? _currentCity;

  Position? get currentPosition => _currentPosition;
  String? get currentAddress => _currentAddress;
  String? get currentCity => _currentCity;

  /// Check and request location permissions
  Future<bool> checkPermissions() async {
    bool serviceEnabled = await Geolocator.isLocationServiceEnabled();
    if (!serviceEnabled) {
      return false;
    }

    LocationPermission permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied) {
        return false;
      }
    }

    if (permission == LocationPermission.deniedForever) {
      return false;
    }

    return true;
  }

  /// Get current location
  Future<Position?> getCurrentLocation() async {
    try {
      final hasPermission = await checkPermissions();
      if (!hasPermission) return null;

      _currentPosition = await Geolocator.getCurrentPosition(
        desiredAccuracy: LocationAccuracy.high,
        timeLimit: const Duration(seconds: 10),
      );

      // Get address from coordinates
      await _getAddressFromCoordinates();

      return _currentPosition;
    } catch (e) {
      debugPrint('Error getting location: $e');
      return null;
    }
  }

  /// Get address from coordinates
  Future<void> _getAddressFromCoordinates() async {
    if (_currentPosition == null) return;

    try {
      final placemarks = await placemarkFromCoordinates(
        _currentPosition!.latitude,
        _currentPosition!.longitude,
      );

      if (placemarks.isNotEmpty) {
        final place = placemarks.first;
        _currentCity = place.locality ?? place.subAdministrativeArea;
        _currentAddress = [
          place.street,
          place.subLocality,
          place.locality,
          place.administrativeArea,
        ].where((s) => s != null && s.isNotEmpty).join(', ');
      }
    } catch (e) {
      debugPrint('Error getting address: $e');
    }
  }

  /// Calculate distance between two points
  double calculateDistance(double lat1, double lon1, double lat2, double lon2) {
    return Geolocator.distanceBetween(lat1, lon1, lat2, lon2) / 1000; // km
  }

  /// Open location settings
  Future<void> openSettings() async {
    await Geolocator.openLocationSettings();
  }
}

/// Location State
class LocationState {
  final Position? position;
  final String? address;
  final String? city;
  final bool isLoading;
  final String? error;
  final bool hasPermission;

  const LocationState({
    this.position,
    this.address,
    this.city,
    this.isLoading = false,
    this.error,
    this.hasPermission = false,
  });

  LocationState copyWith({
    Position? position,
    String? address,
    String? city,
    bool? isLoading,
    String? error,
    bool? hasPermission,
  }) {
    return LocationState(
      position: position ?? this.position,
      address: address ?? this.address,
      city: city ?? this.city,
      isLoading: isLoading ?? this.isLoading,
      error: error,
      hasPermission: hasPermission ?? this.hasPermission,
    );
  }
}

/// Location State Notifier
class LocationNotifier extends StateNotifier<LocationState> {
  final LocationService _locationService;

  LocationNotifier(this._locationService) : super(const LocationState()) {
    _init();
  }

  Future<void> _init() async {
    await refreshLocation();
  }

  Future<void> refreshLocation() async {
    state = state.copyWith(isLoading: true, error: null);

    final hasPermission = await _locationService.checkPermissions();
    if (!hasPermission) {
      state = state.copyWith(
        isLoading: false,
        hasPermission: false,
        error: 'Location permission denied',
      );
      return;
    }

    final position = await _locationService.getCurrentLocation();
    if (position == null) {
      state = state.copyWith(
        isLoading: false,
        hasPermission: true,
        error: 'Could not get location',
      );
      return;
    }

    state = state.copyWith(
      position: position,
      address: _locationService.currentAddress,
      city: _locationService.currentCity,
      isLoading: false,
      hasPermission: true,
    );
  }

  Future<void> openSettings() async {
    await _locationService.openSettings();
  }
}

/// Nearby Providers State
class NearbyProvidersState {
  final List<NearbyProvider> providers;
  final bool isLoading;
  final String? error;
  final String selectedCategory;
  final bool hasMore;
  final int page;

  const NearbyProvidersState({
    this.providers = const [],
    this.isLoading = false,
    this.error,
    this.selectedCategory = 'All',
    this.hasMore = true,
    this.page = 1,
  });

  NearbyProvidersState copyWith({
    List<NearbyProvider>? providers,
    bool? isLoading,
    String? error,
    String? selectedCategory,
    bool? hasMore,
    int? page,
  }) {
    return NearbyProvidersState(
      providers: providers ?? this.providers,
      isLoading: isLoading ?? this.isLoading,
      error: error,
      selectedCategory: selectedCategory ?? this.selectedCategory,
      hasMore: hasMore ?? this.hasMore,
      page: page ?? this.page,
    );
  }
}

/// Nearby Providers Notifier
class NearbyProvidersNotifier extends StateNotifier<NearbyProvidersState> {
  final Ref _ref;
  
  NearbyProvidersNotifier(this._ref) : super(const NearbyProvidersState()) {
    loadProviders();
  }

  Future<void> loadProviders({bool refresh = false}) async {
    if (state.isLoading) return;

    state = state.copyWith(
      isLoading: true,
      error: null,
      page: refresh ? 1 : state.page,
      providers: refresh ? [] : state.providers,
    );

    try {
      // TODO: Replace with actual API call
      await Future.delayed(const Duration(seconds: 1));
      
      final mockProviders = _getMockProviders();
      
      // Filter by category
      final filtered = state.selectedCategory == 'All'
          ? mockProviders
          : mockProviders.where((p) => 
              p.type.toLowerCase() == state.selectedCategory.toLowerCase()
            ).toList();

      state = state.copyWith(
        providers: refresh ? filtered : [...state.providers, ...filtered],
        isLoading: false,
        hasMore: filtered.length >= 20,
        page: state.page + 1,
      );
    } catch (e) {
      state = state.copyWith(
        isLoading: false,
        error: e.toString(),
      );
    }
  }

  void setCategory(String category) {
    if (state.selectedCategory == category) return;
    state = state.copyWith(selectedCategory: category);
    loadProviders(refresh: true);
  }

  Future<void> refresh() async {
    await loadProviders(refresh: true);
  }

  /// Mock data for development
  List<NearbyProvider> _getMockProviders() {
    return [
      NearbyProvider(
        id: '1',
        name: 'Apollo Clinic',
        type: 'Hospital',
        address: 'MG Road, Ernakulam',
        city: 'Kochi',
        latitude: 9.9816,
        longitude: 76.2999,
        distance: 2.3,
        rating: 4.5,
        reviewCount: 120,
        isOpen: true,
        openingHours: '24 hours',
        services: ['Emergency', 'General Medicine', 'Pediatrics'],
        isVerified: true,
      ),
      NearbyProvider(
        id: '2',
        name: 'Dr. Sharma',
        type: 'Doctor',
        specialty: 'General Physician',
        address: 'Panampilly Nagar',
        city: 'Kochi',
        latitude: 9.9571,
        longitude: 76.2932,
        distance: 1.5,
        rating: 4.8,
        reviewCount: 85,
        isOpen: true,
        consultationFee: 500,
        isVerified: true,
      ),
      NearbyProvider(
        id: '3',
        name: 'Lal Path Labs',
        type: 'Lab',
        address: 'Kaloor',
        city: 'Kochi',
        latitude: 9.9894,
        longitude: 76.3047,
        distance: 1.1,
        rating: 4.2,
        reviewCount: 200,
        isOpen: true,
        services: ['Blood Tests', 'Full Body Checkup', 'COVID Testing'],
        isVerified: true,
      ),
      NearbyProvider(
        id: '4',
        name: 'MedPlus Pharmacy',
        type: 'Pharmacy',
        address: 'Edappally',
        city: 'Kochi',
        latitude: 10.0261,
        longitude: 76.3125,
        distance: 0.5,
        rating: 4.0,
        reviewCount: 150,
        isOpen: true,
        openingHours: '8 AM - 11 PM',
        isVerified: true,
      ),
      NearbyProvider(
        id: '5',
        name: 'Sunrise Diagnostic Center',
        type: 'Diagnostic',
        address: 'Kakkanad',
        city: 'Kochi',
        latitude: 10.0159,
        longitude: 76.3419,
        distance: 3.2,
        rating: 4.3,
        reviewCount: 75,
        isOpen: true,
        services: ['X-Ray', 'MRI', 'CT Scan', 'Ultrasound'],
        isVerified: true,
      ),
      NearbyProvider(
        id: '6',
        name: 'City Clinic',
        type: 'Clinic',
        address: 'Marine Drive',
        city: 'Kochi',
        latitude: 9.9816,
        longitude: 76.2740,
        distance: 1.8,
        rating: 4.1,
        reviewCount: 60,
        isOpen: true,
        services: ['General Checkup', 'Vaccination', 'Minor Surgery'],
        isVerified: false,
      ),
    ];
  }
}

// ============================================
// PROVIDERS
// ============================================

final locationServiceProvider = Provider<LocationService>((ref) {
  return LocationService();
});

final locationProvider = StateNotifierProvider<LocationNotifier, LocationState>((ref) {
  final service = ref.watch(locationServiceProvider);
  return LocationNotifier(service);
});

final nearbyProvidersProvider = StateNotifierProvider<NearbyProvidersNotifier, NearbyProvidersState>((ref) {
  return NearbyProvidersNotifier(ref);
});

/// Filtered providers by category
final filteredProvidersProvider = Provider<List<NearbyProvider>>((ref) {
  final state = ref.watch(nearbyProvidersProvider);
  return state.providers;
});
