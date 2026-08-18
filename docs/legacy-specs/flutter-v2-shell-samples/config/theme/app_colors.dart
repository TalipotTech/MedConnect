import 'package:flutter/material.dart';

/// Suham.AI Brand Colors
class AppColors {
  AppColors._();
  
  // Primary Brand Colors
  static const Color primaryBlue = Color(0xFF0EA5E9);
  static const Color primaryBlueDark = Color(0xFF0284C7);
  static const Color aiPurple = Color(0xFF8B5CF6);
  static const Color aiPurpleDark = Color(0xFF7C3AED);
  static const Color healthTeal = Color(0xFF14B8A6);
  static const Color accentCyan = Color(0xFF22D3EE);
  
  // Text Colors
  static const Color textDark = Color(0xFF0F172A);
  static const Color textBody = Color(0xFF334155);
  static const Color textMuted = Color(0xFF64748B);
  static const Color textLight = Color(0xFF94A3B8);
  
  // Background Colors
  static const Color backgroundLight = Color(0xFFF8FAFC);
  static const Color backgroundWhite = Color(0xFFFFFFFF);
  static const Color backgroundGray = Color(0xFFF1F5F9);
  
  // Border Colors
  static const Color borderLight = Color(0xFFE2E8F0);
  static const Color borderMedium = Color(0xFFCBD5E1);
  
  // Status Colors
  static const Color success = Color(0xFF22C55E);
  static const Color successLight = Color(0xFFDCFCE7);
  static const Color warning = Color(0xFFF59E0B);
  static const Color warningLight = Color(0xFFFEF3C7);
  static const Color error = Color(0xFFEF4444);
  static const Color errorLight = Color(0xFFFEE2E2);
  static const Color info = Color(0xFF3B82F6);
  static const Color infoLight = Color(0xFFDBEAFE);
  
  // Gradients
  static const LinearGradient primaryGradient = LinearGradient(
    begin: Alignment.topLeft,
    end: Alignment.bottomRight,
    colors: [primaryBlue, aiPurple],
  );
  
  static const LinearGradient accentGradient = LinearGradient(
    begin: Alignment.centerLeft,
    end: Alignment.centerRight,
    colors: [healthTeal, accentCyan],
  );
  
  static const LinearGradient heroGradient = LinearGradient(
    begin: Alignment.topCenter,
    end: Alignment.bottomCenter,
    colors: [backgroundLight, backgroundWhite],
  );
  
  // Role-based Colors
  static const Color patientColor = primaryBlue;
  static const Color doctorColor = aiPurple;
  static const Color pharmacyColor = healthTeal;
  static const Color labColor = Color(0xFFEC4899); // Pink
  static const Color hospitalColor = Color(0xFFF97316); // Orange
  
  // Category Colors
  static Color getCategoryColor(String category) {
    switch (category.toLowerCase()) {
      case 'doctor':
      case 'doctors':
        return doctorColor;
      case 'pharmacy':
      case 'pharmacies':
      case 'medical store':
        return pharmacyColor;
      case 'lab':
      case 'labs':
      case 'diagnostic':
        return labColor;
      case 'hospital':
      case 'hospitals':
      case 'clinic':
        return hospitalColor;
      default:
        return primaryBlue;
    }
  }
}
