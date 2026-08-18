import 'package:hive/hive.dart';
import '../../../core/enums/user_role.dart';

part 'user_model.g.dart';

@HiveType(typeId: 0)
class UserModel extends HiveObject {
  @HiveField(0)
  final String id;
  
  @HiveField(1)
  final String phone;
  
  @HiveField(2)
  final String? email;
  
  @HiveField(3)
  final String? name;
  
  @HiveField(4)
  final String roleString;
  
  @HiveField(5)
  final bool isVerified;
  
  @HiveField(6)
  final String? profileImageUrl;
  
  @HiveField(7)
  final DateTime createdAt;
  
  @HiveField(8)
  final Map<String, dynamic>? additionalData;

  UserModel({
    required this.id,
    required this.phone,
    this.email,
    this.name,
    required this.roleString,
    this.isVerified = false,
    this.profileImageUrl,
    required this.createdAt,
    this.additionalData,
  });

  UserRole get role => UserRoleExtension.fromString(roleString);

  factory UserModel.fromJson(Map<String, dynamic> json) {
    return UserModel(
      id: json['id'] as String,
      phone: json['phone'] as String,
      email: json['email'] as String?,
      name: json['name'] as String?,
      roleString: json['userType'] as String? ?? json['role'] as String? ?? 'patient',
      isVerified: json['isVerified'] as bool? ?? false,
      profileImageUrl: json['profileImageUrl'] as String?,
      createdAt: DateTime.parse(json['createdAt'] as String? ?? DateTime.now().toIso8601String()),
      additionalData: json['additionalData'] as Map<String, dynamic>?,
    );
  }

  Map<String, dynamic> toJson() {
    return {
      'id': id,
      'phone': phone,
      'email': email,
      'name': name,
      'userType': roleString,
      'isVerified': isVerified,
      'profileImageUrl': profileImageUrl,
      'createdAt': createdAt.toIso8601String(),
      'additionalData': additionalData,
    };
  }

  UserModel copyWith({
    String? id,
    String? phone,
    String? email,
    String? name,
    String? roleString,
    bool? isVerified,
    String? profileImageUrl,
    DateTime? createdAt,
    Map<String, dynamic>? additionalData,
  }) {
    return UserModel(
      id: id ?? this.id,
      phone: phone ?? this.phone,
      email: email ?? this.email,
      name: name ?? this.name,
      roleString: roleString ?? this.roleString,
      isVerified: isVerified ?? this.isVerified,
      profileImageUrl: profileImageUrl ?? this.profileImageUrl,
      createdAt: createdAt ?? this.createdAt,
      additionalData: additionalData ?? this.additionalData,
    );
  }
}

/// Patient-specific data
class PatientModel {
  final String id;
  final String userId;
  final String? fullName;
  final DateTime? dateOfBirth;
  final String? gender;
  final String? bloodGroup;
  final List<String>? allergies;
  final List<String>? chronicConditions;
  final String? emergencyContact;

  PatientModel({
    required this.id,
    required this.userId,
    this.fullName,
    this.dateOfBirth,
    this.gender,
    this.bloodGroup,
    this.allergies,
    this.chronicConditions,
    this.emergencyContact,
  });

  factory PatientModel.fromJson(Map<String, dynamic> json) {
    return PatientModel(
      id: json['id'] as String,
      userId: json['userId'] as String,
      fullName: json['fullName'] as String?,
      dateOfBirth: json['dateOfBirth'] != null 
          ? DateTime.parse(json['dateOfBirth'] as String) 
          : null,
      gender: json['gender'] as String?,
      bloodGroup: json['bloodGroup'] as String?,
      allergies: (json['allergies'] as List<dynamic>?)?.cast<String>(),
      chronicConditions: (json['chronicConditions'] as List<dynamic>?)?.cast<String>(),
      emergencyContact: json['emergencyContact'] as String?,
    );
  }
}

/// Provider-specific data (Doctor, Pharmacy, Lab, Hospital)
class ProviderModel {
  final String id;
  final String userId;
  final String businessName;
  final String businessType; // Pharmacy, Lab, Doctor, Hospital
  final String? licenseNumber;
  final String? gstNumber;
  final String? address;
  final String? city;
  final String? state;
  final String? pincode;
  final double? latitude;
  final double? longitude;
  final String? logoUrl;
  final String verificationStatus; // Pending, Approved, Rejected
  final double? rating;
  final int? reviewCount;
  final Map<String, dynamic>? operatingHours;
  final List<String>? services;

  ProviderModel({
    required this.id,
    required this.userId,
    required this.businessName,
    required this.businessType,
    this.licenseNumber,
    this.gstNumber,
    this.address,
    this.city,
    this.state,
    this.pincode,
    this.latitude,
    this.longitude,
    this.logoUrl,
    this.verificationStatus = 'Pending',
    this.rating,
    this.reviewCount,
    this.operatingHours,
    this.services,
  });

  factory ProviderModel.fromJson(Map<String, dynamic> json) {
    return ProviderModel(
      id: json['id'] as String,
      userId: json['userId'] as String,
      businessName: json['businessName'] as String,
      businessType: json['businessType'] as String,
      licenseNumber: json['licenseNumber'] as String?,
      gstNumber: json['gstNumber'] as String?,
      address: json['address'] as String?,
      city: json['city'] as String?,
      state: json['state'] as String?,
      pincode: json['pincode'] as String?,
      latitude: (json['latitude'] as num?)?.toDouble(),
      longitude: (json['longitude'] as num?)?.toDouble(),
      logoUrl: json['logoUrl'] as String?,
      verificationStatus: json['verificationStatus'] as String? ?? 'Pending',
      rating: (json['rating'] as num?)?.toDouble(),
      reviewCount: json['reviewCount'] as int?,
      operatingHours: json['operatingHours'] as Map<String, dynamic>?,
      services: (json['services'] as List<dynamic>?)?.cast<String>(),
    );
  }

  bool get isVerified => verificationStatus == 'Approved';
  
  String get fullAddress {
    final parts = [address, city, state, pincode]
        .where((p) => p != null && p.isNotEmpty)
        .toList();
    return parts.join(', ');
  }
}

/// Doctor-specific data
class DoctorModel extends ProviderModel {
  final String? specialty;
  final String? qualification;
  final int? experienceYears;
  final double? consultationFee;
  final List<String>? languages;
  final String? bio;
  final bool isAvailableOnline;

  DoctorModel({
    required super.id,
    required super.userId,
    required super.businessName,
    super.businessType = 'Doctor',
    super.licenseNumber,
    super.address,
    super.city,
    super.state,
    super.pincode,
    super.latitude,
    super.longitude,
    super.logoUrl,
    super.verificationStatus,
    super.rating,
    super.reviewCount,
    super.operatingHours,
    this.specialty,
    this.qualification,
    this.experienceYears,
    this.consultationFee,
    this.languages,
    this.bio,
    this.isAvailableOnline = false,
  });

  factory DoctorModel.fromJson(Map<String, dynamic> json) {
    return DoctorModel(
      id: json['id'] as String,
      userId: json['userId'] as String,
      businessName: json['name'] as String? ?? json['businessName'] as String,
      licenseNumber: json['registrationNumber'] as String? ?? json['licenseNumber'] as String?,
      address: json['address'] as String?,
      city: json['city'] as String?,
      state: json['state'] as String?,
      pincode: json['pincode'] as String?,
      latitude: (json['latitude'] as num?)?.toDouble(),
      longitude: (json['longitude'] as num?)?.toDouble(),
      logoUrl: json['profileImageUrl'] as String? ?? json['logoUrl'] as String?,
      verificationStatus: json['verificationStatus'] as String? ?? 'Pending',
      rating: (json['rating'] as num?)?.toDouble(),
      reviewCount: json['reviewCount'] as int?,
      operatingHours: json['operatingHours'] as Map<String, dynamic>?,
      specialty: json['specialty'] as String?,
      qualification: json['qualification'] as String?,
      experienceYears: json['experienceYears'] as int?,
      consultationFee: (json['consultationFee'] as num?)?.toDouble(),
      languages: (json['languages'] as List<dynamic>?)?.cast<String>(),
      bio: json['bio'] as String?,
      isAvailableOnline: json['isAvailableOnline'] as bool? ?? false,
    );
  }

  String get displayName => 'Dr. $businessName';
}
