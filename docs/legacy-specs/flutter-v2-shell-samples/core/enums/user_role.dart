import 'package:flutter/material.dart';
import '../../config/theme/app_colors.dart';

/// User roles in the Suham.AI platform
enum UserRole {
  guest,      // Not logged in
  patient,    // Regular user
  doctor,     // Medical practitioner
  pharmacy,   // Pharmacy / Medical Store
  lab,        // Lab / Diagnostic Center
  hospital,   // Hospital / Clinic (multi-doctor)
}

/// Extension to add helper methods to UserRole
extension UserRoleExtension on UserRole {
  /// Display name for the role
  String get displayName {
    switch (this) {
      case UserRole.guest:
        return 'Guest';
      case UserRole.patient:
        return 'Patient';
      case UserRole.doctor:
        return 'Doctor';
      case UserRole.pharmacy:
        return 'Pharmacy';
      case UserRole.lab:
        return 'Lab / Diagnostic';
      case UserRole.hospital:
        return 'Hospital / Clinic';
    }
  }
  
  /// Description for role selection
  String get description {
    switch (this) {
      case UserRole.guest:
        return 'Browse and explore';
      case UserRole.patient:
        return 'Book appointments, scan prescriptions, manage health records';
      case UserRole.doctor:
        return 'Manage patients, appointments, and prescriptions';
      case UserRole.pharmacy:
        return 'Scan prescriptions, manage inventory, serve customers';
      case UserRole.lab:
        return 'Manage test bookings, upload results, maintain catalog';
      case UserRole.hospital:
        return 'Multi-doctor management, departments, appointments';
    }
  }
  
  /// Icon for the role
  IconData get icon {
    switch (this) {
      case UserRole.guest:
        return Icons.person_outline;
      case UserRole.patient:
        return Icons.person;
      case UserRole.doctor:
        return Icons.medical_services;
      case UserRole.pharmacy:
        return Icons.local_pharmacy;
      case UserRole.lab:
        return Icons.science;
      case UserRole.hospital:
        return Icons.local_hospital;
    }
  }
  
  /// Color for the role
  Color get color {
    switch (this) {
      case UserRole.guest:
        return AppColors.textMuted;
      case UserRole.patient:
        return AppColors.patientColor;
      case UserRole.doctor:
        return AppColors.doctorColor;
      case UserRole.pharmacy:
        return AppColors.pharmacyColor;
      case UserRole.lab:
        return AppColors.labColor;
      case UserRole.hospital:
        return AppColors.hospitalColor;
    }
  }
  
  /// Home route for the role
  String get homeRoute {
    switch (this) {
      case UserRole.guest:
        return '/home';
      case UserRole.patient:
        return '/patient';
      case UserRole.doctor:
        return '/doctor';
      case UserRole.pharmacy:
        return '/pharmacy';
      case UserRole.lab:
        return '/lab';
      case UserRole.hospital:
        return '/hospital';
    }
  }
  
  /// Whether this role is a provider (non-patient)
  bool get isProvider {
    return this == UserRole.doctor ||
           this == UserRole.pharmacy ||
           this == UserRole.lab ||
           this == UserRole.hospital;
  }
  
  /// Whether this role can scan prescriptions
  bool get canScanPrescription {
    return this == UserRole.patient ||
           this == UserRole.doctor ||
           this == UserRole.pharmacy ||
           this == UserRole.hospital;
  }
  
  /// Whether this role can book appointments
  bool get canBookAppointment {
    return this == UserRole.patient || this == UserRole.guest;
  }
  
  /// Parse from string
  static UserRole fromString(String? value) {
    switch (value?.toLowerCase()) {
      case 'patient':
        return UserRole.patient;
      case 'doctor':
        return UserRole.doctor;
      case 'pharmacy':
        return UserRole.pharmacy;
      case 'lab':
        return UserRole.lab;
      case 'hospital':
        return UserRole.hospital;
      default:
        return UserRole.guest;
    }
  }
  
  /// Convert to string for API
  String toApiString() {
    switch (this) {
      case UserRole.guest:
        return 'Guest';
      case UserRole.patient:
        return 'Patient';
      case UserRole.doctor:
        return 'Doctor';
      case UserRole.pharmacy:
        return 'Pharmacy';
      case UserRole.lab:
        return 'Lab';
      case UserRole.hospital:
        return 'Hospital';
    }
  }
}

/// Roles available for registration (excludes guest)
final List<UserRole> registrableRoles = [
  UserRole.patient,
  UserRole.doctor,
  UserRole.pharmacy,
  UserRole.lab,
  UserRole.hospital,
];
