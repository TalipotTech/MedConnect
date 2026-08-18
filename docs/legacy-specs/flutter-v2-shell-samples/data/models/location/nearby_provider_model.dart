import 'dart:math';
import 'package:geolocator/geolocator.dart';

/// Nearby Provider Model - Represents any healthcare provider
class NearbyProvider {
  final String id;
  final String name;
  final String type; // Doctor, Pharmacy, Lab, Hospital, Clinic, Diagnostic
  final String? specialty; // For doctors
  final String address;
  final String? city;
  final double latitude;
  final double longitude;
  final double? distance; // in km
  final double? rating;
  final int? reviewCount;
  final String? imageUrl;
  final bool isOpen;
  final String? openingHours;
  final String? phone;
  final List<String>? services;
  final double? consultationFee;
  final bool isVerified;

  NearbyProvider({
    required this.id,
    required this.name,
    required this.type,
    this.specialty,
    required this.address,
    this.city,
    required this.latitude,
    required this.longitude,
    this.distance,
    this.rating,
    this.reviewCount,
    this.imageUrl,
    this.isOpen = true,
    this.openingHours,
    this.phone,
    this.services,
    this.consultationFee,
    this.isVerified = false,
  });

  factory NearbyProvider.fromJson(Map<String, dynamic> json) {
    return NearbyProvider(
      id: json['id'] as String,
      name: json['name'] as String? ?? json['businessName'] as String,
      type: json['type'] as String? ?? json['businessType'] as String,
      specialty: json['specialty'] as String?,
      address: json['address'] as String? ?? '',
      city: json['city'] as String?,
      latitude: (json['latitude'] as num).toDouble(),
      longitude: (json['longitude'] as num).toDouble(),
      distance: (json['distance'] as num?)?.toDouble(),
      rating: (json['rating'] as num?)?.toDouble(),
      reviewCount: json['reviewCount'] as int?,
      imageUrl: json['imageUrl'] as String? ?? json['logoUrl'] as String?,
      isOpen: json['isOpen'] as bool? ?? true,
      openingHours: json['openingHours'] as String?,
      phone: json['phone'] as String?,
      services: (json['services'] as List<dynamic>?)?.cast<String>(),
      consultationFee: (json['consultationFee'] as num?)?.toDouble(),
      isVerified: json['isVerified'] as bool? ?? false,
    );
  }

  /// Calculate distance from a position
  NearbyProvider withDistanceFrom(Position position) {
    final dist = _calculateDistance(
      position.latitude,
      position.longitude,
      latitude,
      longitude,
    );
    return NearbyProvider(
      id: id,
      name: name,
      type: type,
      specialty: specialty,
      address: address,
      city: city,
      latitude: latitude,
      longitude: longitude,
      distance: dist,
      rating: rating,
      reviewCount: reviewCount,
      imageUrl: imageUrl,
      isOpen: isOpen,
      openingHours: openingHours,
      phone: phone,
      services: services,
      consultationFee: consultationFee,
      isVerified: isVerified,
    );
  }

  /// Haversine formula for distance calculation
  double _calculateDistance(double lat1, double lon1, double lat2, double lon2) {
    const double earthRadius = 6371; // km
    final dLat = _toRadians(lat2 - lat1);
    final dLon = _toRadians(lon2 - lon1);
    final a = sin(dLat / 2) * sin(dLat / 2) +
        cos(_toRadians(lat1)) * cos(_toRadians(lat2)) *
        sin(dLon / 2) * sin(dLon / 2);
    final c = 2 * atan2(sqrt(a), sqrt(1 - a));
    return earthRadius * c;
  }

  double _toRadians(double degree) => degree * pi / 180;

  String get distanceText {
    if (distance == null) return '';
    if (distance! < 1) {
      return '${(distance! * 1000).toInt()} m';
    }
    return '${distance!.toStringAsFixed(1)} km';
  }

  String get ratingText {
    if (rating == null) return 'New';
    return rating!.toStringAsFixed(1);
  }

  String get typeIcon {
    switch (type.toLowerCase()) {
      case 'doctor':
        return '👨‍⚕️';
      case 'pharmacy':
      case 'medical store':
        return '💊';
      case 'lab':
      case 'diagnostic':
        return '🔬';
      case 'hospital':
        return '🏥';
      case 'clinic':
        return '🩺';
      default:
        return '🏨';
    }
  }

  bool get canBookAppointment {
    final bookableTypes = ['doctor', 'clinic', 'hospital', 'lab', 'diagnostic'];
    return bookableTypes.contains(type.toLowerCase());
  }
}

/// Provider Category for filtering
class ProviderCategory {
  final String id;
  final String name;
  final String icon;
  final int count;

  const ProviderCategory({
    required this.id,
    required this.name,
    required this.icon,
    this.count = 0,
  });

  static const List<ProviderCategory> all = [
    ProviderCategory(id: 'all', name: 'All', icon: '🏥'),
    ProviderCategory(id: 'doctor', name: 'Doctors', icon: '👨‍⚕️'),
    ProviderCategory(id: 'pharmacy', name: 'Pharmacy', icon: '💊'),
    ProviderCategory(id: 'lab', name: 'Labs', icon: '🔬'),
    ProviderCategory(id: 'hospital', name: 'Hospitals', icon: '🏥'),
    ProviderCategory(id: 'clinic', name: 'Clinics', icon: '🩺'),
  ];
}

/// Search/Filter parameters
class ProviderSearchParams {
  final String? query;
  final String? category;
  final double? maxDistance; // km
  final double? minRating;
  final bool? isOpenNow;
  final String? sortBy; // distance, rating, name
  final int page;
  final int limit;

  const ProviderSearchParams({
    this.query,
    this.category,
    this.maxDistance,
    this.minRating,
    this.isOpenNow,
    this.sortBy = 'distance',
    this.page = 1,
    this.limit = 20,
  });

  Map<String, dynamic> toQueryParams() {
    return {
      if (query != null && query!.isNotEmpty) 'q': query,
      if (category != null && category != 'all') 'type': category,
      if (maxDistance != null) 'maxDistance': maxDistance.toString(),
      if (minRating != null) 'minRating': minRating.toString(),
      if (isOpenNow != null) 'isOpen': isOpenNow.toString(),
      'sortBy': sortBy ?? 'distance',
      'page': page.toString(),
      'limit': limit.toString(),
    };
  }

  ProviderSearchParams copyWith({
    String? query,
    String? category,
    double? maxDistance,
    double? minRating,
    bool? isOpenNow,
    String? sortBy,
    int? page,
    int? limit,
  }) {
    return ProviderSearchParams(
      query: query ?? this.query,
      category: category ?? this.category,
      maxDistance: maxDistance ?? this.maxDistance,
      minRating: minRating ?? this.minRating,
      isOpenNow: isOpenNow ?? this.isOpenNow,
      sortBy: sortBy ?? this.sortBy,
      page: page ?? this.page,
      limit: limit ?? this.limit,
    );
  }
}
