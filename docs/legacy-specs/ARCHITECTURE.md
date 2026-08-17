# Suham.AI Flutter App Architecture

## 📱 App Overview

A multi-role healthcare platform serving:
- **Patients** - Scan prescriptions, book appointments, upload documents, get AI health alerts
- **Doctors** - Manage appointments, view patient records, digital prescriptions
- **Pharmacies/Medical Stores** - Scan & fulfill prescriptions, manage inventory
- **Labs & Diagnostic Centers** - Manage test bookings, upload results
- **Hospitals & Clinics** - Multi-doctor management, appointments, patient records

---

## 🏗️ Project Structure

```
lib/
├── main.dart                           # App entry point
├── app.dart                            # MaterialApp with routing
│
├── config/
│   ├── app_config.dart                 # API URLs, keys
│   ├── theme/
│   │   ├── app_theme.dart              # Light/dark themes
│   │   ├── app_colors.dart             # Brand colors
│   │   ├── app_typography.dart         # Text styles
│   │   └── app_dimensions.dart         # Spacing, sizes
│   └── routes/
│       ├── app_routes.dart             # Route names
│       └── app_router.dart             # Route generator
│
├── core/
│   ├── constants/
│   │   ├── api_constants.dart          # API endpoints
│   │   ├── app_constants.dart          # App-wide constants
│   │   └── storage_keys.dart           # SharedPrefs keys
│   ├── enums/
│   │   ├── user_role.dart              # UserRole enum
│   │   ├── appointment_status.dart     # Appointment states
│   │   └── document_type.dart          # Medical document types
│   ├── errors/
│   │   ├── exceptions.dart             # Custom exceptions
│   │   └── failures.dart               # Failure classes
│   └── utils/
│       ├── validators.dart             # Form validators
│       ├── formatters.dart             # Date, phone formatters
│       ├── helpers.dart                # Utility functions
│       └── extensions.dart             # Dart extensions
│
├── data/
│   ├── models/
│   │   ├── user/
│   │   │   ├── user_model.dart
│   │   │   ├── patient_model.dart
│   │   │   ├── doctor_model.dart
│   │   │   ├── pharmacy_model.dart
│   │   │   └── lab_model.dart
│   │   ├── prescription/
│   │   │   ├── prescription_model.dart
│   │   │   └── medication_model.dart
│   │   ├── appointment/
│   │   │   └── appointment_model.dart
│   │   ├── document/
│   │   │   └── medical_document_model.dart
│   │   └── location/
│   │       └── nearby_provider_model.dart
│   ├── repositories/
│   │   ├── auth_repository.dart
│   │   ├── user_repository.dart
│   │   ├── prescription_repository.dart
│   │   ├── appointment_repository.dart
│   │   ├── document_repository.dart
│   │   └── location_repository.dart
│   └── datasources/
│       ├── remote/
│       │   ├── api_client.dart         # Dio HTTP client
│       │   ├── auth_api.dart
│       │   ├── prescription_api.dart
│       │   └── appointment_api.dart
│       └── local/
│           ├── secure_storage.dart     # Tokens
│           ├── shared_prefs.dart       # Settings
│           └── hive_storage.dart       # Offline cache
│
├── services/
│   ├── auth_service.dart               # Authentication logic
│   ├── location_service.dart           # GPS & nearby search
│   ├── camera_service.dart             # Camera for scanning
│   ├── notification_service.dart       # Push notifications
│   ├── ai_health_service.dart          # AI document analysis
│   └── analytics_service.dart          # Usage tracking
│
├── providers/                          # State Management (Riverpod/Provider)
│   ├── auth_provider.dart
│   ├── user_provider.dart
│   ├── location_provider.dart
│   ├── prescription_provider.dart
│   ├── appointment_provider.dart
│   └── health_alert_provider.dart
│
├── features/                           # Feature-based modules
│   │
│   ├── splash/
│   │   └── splash_screen.dart
│   │
│   ├── onboarding/
│   │   ├── onboarding_screen.dart
│   │   └── widgets/
│   │       └── onboarding_page.dart
│   │
│   ├── auth/
│   │   ├── screens/
│   │   │   ├── login_screen.dart
│   │   │   ├── register_screen.dart
│   │   │   ├── role_selection_screen.dart
│   │   │   ├── otp_verification_screen.dart
│   │   │   └── forgot_password_screen.dart
│   │   ├── widgets/
│   │   │   ├── phone_input.dart
│   │   │   ├── otp_input.dart
│   │   │   └── role_card.dart
│   │   └── providers/
│   │       └── auth_state_provider.dart
│   │
│   ├── home/                           # First-time/Guest home
│   │   ├── screens/
│   │   │   └── guest_home_screen.dart  # Shows nearby providers
│   │   ├── widgets/
│   │   │   ├── search_bar.dart
│   │   │   ├── category_chips.dart
│   │   │   ├── nearby_providers_list.dart
│   │   │   ├── provider_card.dart
│   │   │   └── quick_actions.dart
│   │   └── providers/
│   │       └── nearby_providers_provider.dart
│   │
│   ├── dashboards/                     # Role-based dashboards
│   │   │
│   │   ├── patient/
│   │   │   ├── screens/
│   │   │   │   ├── patient_home_screen.dart
│   │   │   │   ├── my_prescriptions_screen.dart
│   │   │   │   ├── my_appointments_screen.dart
│   │   │   │   ├── my_documents_screen.dart
│   │   │   │   └── health_alerts_screen.dart
│   │   │   ├── widgets/
│   │   │   │   ├── health_summary_card.dart
│   │   │   │   ├── upcoming_appointment_card.dart
│   │   │   │   ├── recent_prescription_card.dart
│   │   │   │   └── health_alert_banner.dart
│   │   │   └── providers/
│   │   │       └── patient_dashboard_provider.dart
│   │   │
│   │   ├── doctor/
│   │   │   ├── screens/
│   │   │   │   ├── doctor_home_screen.dart
│   │   │   │   ├── appointments_screen.dart
│   │   │   │   ├── patients_screen.dart
│   │   │   │   └── schedule_screen.dart
│   │   │   ├── widgets/
│   │   │   │   ├── today_appointments_list.dart
│   │   │   │   ├── patient_queue_card.dart
│   │   │   │   └── quick_stats_card.dart
│   │   │   └── providers/
│   │   │       └── doctor_dashboard_provider.dart
│   │   │
│   │   ├── pharmacy/
│   │   │   ├── screens/
│   │   │   │   ├── pharmacy_home_screen.dart
│   │   │   │   ├── scan_prescription_screen.dart
│   │   │   │   ├── prescription_history_screen.dart
│   │   │   │   └── inventory_screen.dart
│   │   │   ├── widgets/
│   │   │   │   ├── scan_button.dart
│   │   │   │   ├── recent_scans_list.dart
│   │   │   │   └── medicine_stock_card.dart
│   │   │   └── providers/
│   │   │       └── pharmacy_dashboard_provider.dart
│   │   │
│   │   ├── lab/
│   │   │   ├── screens/
│   │   │   │   ├── lab_home_screen.dart
│   │   │   │   ├── test_bookings_screen.dart
│   │   │   │   ├── upload_results_screen.dart
│   │   │   │   └── test_catalog_screen.dart
│   │   │   ├── widgets/
│   │   │   │   ├── pending_tests_list.dart
│   │   │   │   └── test_booking_card.dart
│   │   │   └── providers/
│   │   │       └── lab_dashboard_provider.dart
│   │   │
│   │   └── hospital/
│   │       ├── screens/
│   │       │   ├── hospital_home_screen.dart
│   │       │   ├── doctors_management_screen.dart
│   │       │   └── departments_screen.dart
│   │       └── widgets/
│   │           └── department_card.dart
│   │
│   ├── prescription/
│   │   ├── screens/
│   │   │   ├── scan_screen.dart
│   │   │   ├── prescription_result_screen.dart
│   │   │   ├── prescription_detail_screen.dart
│   │   │   └── medicine_info_screen.dart
│   │   ├── widgets/
│   │   │   ├── camera_overlay.dart
│   │   │   ├── scanning_animation.dart
│   │   │   ├── medication_card.dart
│   │   │   ├── medicine_detail_sheet.dart
│   │   │   └── ai_chat_widget.dart
│   │   └── providers/
│   │       └── scan_provider.dart
│   │
│   ├── appointment/
│   │   ├── screens/
│   │   │   ├── search_doctors_screen.dart
│   │   │   ├── doctor_profile_screen.dart
│   │   │   ├── book_appointment_screen.dart
│   │   │   ├── appointment_confirmation_screen.dart
│   │   │   └── appointment_detail_screen.dart
│   │   ├── widgets/
│   │   │   ├── doctor_card.dart
│   │   │   ├── time_slot_picker.dart
│   │   │   ├── date_picker_strip.dart
│   │   │   └── appointment_status_chip.dart
│   │   └── providers/
│   │       └── appointment_provider.dart
│   │
│   ├── documents/
│   │   ├── screens/
│   │   │   ├── upload_document_screen.dart
│   │   │   ├── document_viewer_screen.dart
│   │   │   └── documents_list_screen.dart
│   │   ├── widgets/
│   │   │   ├── document_type_selector.dart
│   │   │   ├── document_thumbnail.dart
│   │   │   └── ai_analysis_card.dart
│   │   └── providers/
│   │       └── documents_provider.dart
│   │
│   ├── search/
│   │   ├── screens/
│   │   │   ├── search_screen.dart
│   │   │   └── search_results_screen.dart
│   │   ├── widgets/
│   │   │   ├── search_filters.dart
│   │   │   └── map_view.dart
│   │   └── providers/
│   │       └── search_provider.dart
│   │
│   ├── profile/
│   │   ├── screens/
│   │   │   ├── profile_screen.dart
│   │   │   ├── edit_profile_screen.dart
│   │   │   └── settings_screen.dart
│   │   └── widgets/
│   │       ├── profile_header.dart
│   │       └── settings_tile.dart
│   │
│   └── notifications/
│       ├── screens/
│       │   └── notifications_screen.dart
│       └── widgets/
│           └── notification_tile.dart
│
└── shared/
    ├── widgets/
    │   ├── buttons/
    │   │   ├── primary_button.dart
    │   │   ├── secondary_button.dart
    │   │   └── icon_button.dart
    │   ├── cards/
    │   │   ├── base_card.dart
    │   │   └── gradient_card.dart
    │   ├── inputs/
    │   │   ├── custom_text_field.dart
    │   │   ├── phone_field.dart
    │   │   ├── search_field.dart
    │   │   └── dropdown_field.dart
    │   ├── dialogs/
    │   │   ├── confirm_dialog.dart
    │   │   ├── loading_dialog.dart
    │   │   └── error_dialog.dart
    │   ├── loaders/
    │   │   ├── shimmer_loader.dart
    │   │   ├── skeleton_loader.dart
    │   │   └── pulse_loader.dart
    │   ├── empty_states/
    │   │   ├── empty_list.dart
    │   │   └── error_view.dart
    │   └── misc/
    │       ├── rating_stars.dart
    │       ├── avatar.dart
    │       ├── badge.dart
    │       └── divider.dart
    ├── layouts/
    │   ├── app_scaffold.dart           # Base scaffold with drawer
    │   ├── role_based_layout.dart      # Different layouts per role
    │   └── bottom_nav_layout.dart      # Bottom navigation wrapper
    └── navigation/
        ├── app_drawer.dart             # Side drawer
        ├── bottom_nav_bar.dart         # Bottom navigation
        └── role_navigator.dart         # Role-based navigation helper
```

---

## 🔐 Authentication & Navigation Flow

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           APP NAVIGATION FLOW                                │
├─────────────────────────────────────────────────────────────────────────────┤
│                                                                              │
│  ┌─────────────┐                                                            │
│  │   App Start │                                                            │
│  └──────┬──────┘                                                            │
│         │                                                                    │
│         ▼                                                                    │
│  ┌─────────────────┐     ┌──────────────────────────────────────────────┐  │
│  │  Splash Screen  │────►│  Check Auth State (SharedPrefs/SecureStorage)│  │
│  └─────────────────┘     └───────────────────┬──────────────────────────┘  │
│                                              │                              │
│                    ┌─────────────────────────┼─────────────────────────┐   │
│                    │                         │                         │   │
│                    ▼                         ▼                         ▼   │
│         ┌───────────────────┐    ┌────────────────┐    ┌──────────────┐   │
│         │   First Time?     │    │ Has Token but  │    │  Logged In   │   │
│         │   (No data)       │    │ Expired?       │    │  Valid Token │   │
│         └─────────┬─────────┘    └───────┬────────┘    └──────┬───────┘   │
│                   │                      │                     │           │
│                   ▼                      ▼                     │           │
│         ┌───────────────────┐    ┌────────────────┐           │           │
│         │   Onboarding      │    │  Login Screen  │           │           │
│         │   (3 slides)      │    │                │           │           │
│         └─────────┬─────────┘    └───────┬────────┘           │           │
│                   │                      │                     │           │
│                   ▼                      │                     │           │
│         ┌───────────────────┐            │                     │           │
│         │   Guest Home      │            │                     │           │
│         │   (Nearby list)   │            │                     │           │
│         │                   │            │                     │           │
│         │  [Login] [Skip]   │            │                     │           │
│         └─────────┬─────────┘            │                     │           │
│                   │                      │                     │           │
│         ┌─────────┴──────────────────────┴─────────────────────┘           │
│         │                                                                   │
│         ▼                                                                   │
│  ┌─────────────────────────────────────────────────────────────────────┐   │
│  │                        ROLE-BASED REDIRECT                           │   │
│  │                                                                      │   │
│  │  ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐ ┌──────────┐  │   │
│  │  │ Patient  │ │  Doctor  │ │ Pharmacy │ │   Lab    │ │ Hospital │  │   │
│  │  │ Dashboard│ │ Dashboard│ │ Dashboard│ │ Dashboard│ │ Dashboard│  │   │
│  │  └──────────┘ └──────────┘ └──────────┘ └──────────┘ └──────────┘  │   │
│  └─────────────────────────────────────────────────────────────────────┘   │
│                                                                              │
└─────────────────────────────────────────────────────────────────────────────┘
```

---

## 👥 User Roles & Features Matrix

| Feature | Patient | Doctor | Pharmacy | Lab | Hospital |
|---------|:-------:|:------:|:--------:|:---:|:--------:|
| View Nearby Providers | ✅ | ✅ | ✅ | ✅ | ✅ |
| Scan Prescription | ✅ | ✅ | ✅ | ❌ | ✅ |
| Book Appointment | ✅ | ❌ | ❌ | ❌ | ❌ |
| Manage Appointments | ✅ | ✅ | ❌ | ✅ | ✅ |
| Upload Documents | ✅ | ✅ | ❌ | ✅ | ✅ |
| AI Health Alerts | ✅ | ❌ | ❌ | ❌ | ❌ |
| Medicine Info Chat | ✅ | ✅ | ✅ | ❌ | ✅ |
| Patient Management | ❌ | ✅ | ✅ | ✅ | ✅ |
| Inventory Management | ❌ | ❌ | ✅ | ✅ | ✅ |
| Upload Lab Results | ❌ | ❌ | ❌ | ✅ | ✅ |
| Multi-Doctor Mgmt | ❌ | ❌ | ❌ | ❌ | ✅ |

---

## 📱 Bottom Navigation Per Role

### Patient
```
[ Home ] [ Search ] [ Scan ] [ Documents ] [ Profile ]
```

### Doctor
```
[ Home ] [ Appointments ] [ Patients ] [ Schedule ] [ Profile ]
```

### Pharmacy
```
[ Home ] [ Scan ] [ History ] [ Inventory ] [ Profile ]
```

### Lab
```
[ Home ] [ Bookings ] [ Upload ] [ Tests ] [ Profile ]
```

### Hospital
```
[ Home ] [ Doctors ] [ Appointments ] [ Departments ] [ Settings ]
```

---

## 🎨 Screen Wireframes

### Guest Home (First Time User)
```
┌─────────────────────────────────────────┐
│ 📍 Kochi, Kerala         [🔔] [👤 Login]│
├─────────────────────────────────────────┤
│                                         │
│  ┌─────────────────────────────────────┐│
│  │ 🔍 Search doctors, labs, pharmacies │││
│  └─────────────────────────────────────┘│
│                                         │
│  [ Doctors ] [ Labs ] [ Pharmacy ] [+]  │
│                                         │
│  ─────────────────────────────────────  │
│  📍 Nearby Healthcare Providers         │
│  ─────────────────────────────────────  │
│                                         │
│  ┌─────────────────────────────────────┐│
│  │ 🏥 Apollo Clinic           2.3 km   ││
│  │ ⭐ 4.5 (120 reviews)                ││
│  │ General Medicine, Pediatrics        ││
│  │                    [Book Appointment]││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │ 🔬 Lal Path Labs           1.1 km   ││
│  │ ⭐ 4.2 (85 reviews)                 ││
│  │ Blood Tests, Full Body Checkup      ││
│  │                      [Book Test]    ││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │ 💊 MedPlus Pharmacy        0.5 km   ││
│  │ ⭐ 4.0 (200 reviews)                ││
│  │ Open 24 hours                       ││
│  │                       [Get Directions]│
│  └─────────────────────────────────────┘│
│                                         │
└─────────────────────────────────────────┘
│ [Home] [Search] [📷Scan] [Login] [Help] │
└─────────────────────────────────────────┘
```

### Registration - Role Selection
```
┌─────────────────────────────────────────┐
│ ←                                       │
├─────────────────────────────────────────┤
│                                         │
│        Create Your Account              │
│                                         │
│   Tell us who you are                   │
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  👤  I'm a Patient                  ││
│  │      Book appointments, manage Rx   ││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  👨‍⚕️  I'm a Doctor                  ││
│  │      Manage patients & appointments ││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  💊  Pharmacy / Medical Store       ││
│  │      Scan prescriptions, inventory  ││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  🔬  Lab / Diagnostic Center        ││
│  │      Manage tests & results         ││
│  └─────────────────────────────────────┘│
│                                         │
│  ┌─────────────────────────────────────┐│
│  │  🏥  Hospital / Clinic              ││
│  │      Multi-department management    ││
│  └─────────────────────────────────────┘│
│                                         │
│      Already have an account? Login     │
│                                         │
└─────────────────────────────────────────┘
```

### Patient Dashboard
```
┌─────────────────────────────────────────┐
│ Good Morning, John! 👋      [🔔] [👤]   │
├─────────────────────────────────────────┤
│                                         │
│  ┌─────────────────────────────────────┐│
│  │ ⚠️ Health Alert                     ││
│  │ Your BP readings suggest you should ││
│  │ consult a cardiologist.             ││
│  │              [Find Cardiologist →]  ││
│  └─────────────────────────────────────┘│
│                                         │
│  ───── Quick Actions ─────────────────  │
│  ┌────────┐ ┌────────┐ ┌────────┐      │
│  │  📷   ││  📅   ││  📄   │      │
│  │ Scan  ││ Book  ││Upload │      │
│  │  Rx   ││ Appt  ││ Doc   │      │
│  └────────┘ └────────┘ └────────┘      │
│                                         │
│  ───── Upcoming Appointments ─────────  │
│  ┌─────────────────────────────────────┐│
│  │ 👨‍⚕️ Dr. Sharma                      ││
│  │ Tomorrow, 10:30 AM                  ││
│  │ Apollo Clinic, Kochi                ││
│  │            [View] [Reschedule]      ││
│  └─────────────────────────────────────┘│
│                                         │
│  ───── Recent Prescriptions ──────────  │
│  ┌─────────────────────────────────────┐│
│  │ 📋 Dr. Patel - Dec 20, 2025         ││
│  │ 3 medications                       ││
│  │                         [View →]    ││
│  └─────────────────────────────────────┘│
│                                         │
│  ───── My Documents ──────────────────  │
│  ┌────────┐ ┌────────┐ ┌────────┐      │
│  │ Blood │ │ X-Ray │ │ ECG   │ [+]   │
│  │ Report │ │       │ │       │      │
│  └────────┘ └────────┘ └────────┘      │
│                                         │
└─────────────────────────────────────────┘
│[Home][Search][📷Scan][Documents][Profile]│
└─────────────────────────────────────────┘
```

---

## 🔧 Technical Implementation Notes

### State Management: Riverpod (Recommended)
- Type-safe
- Compile-time safety
- Easy testing
- Great for role-based access

### Key Packages
```yaml
dependencies:
  flutter_riverpod: ^2.4.9      # State management
  go_router: ^13.0.0            # Declarative routing
  dio: ^5.4.0                   # HTTP client
  hive_flutter: ^1.1.0          # Local storage
  flutter_secure_storage: ^9.0.0 # Secure tokens
  geolocator: ^10.1.0           # Location
  google_maps_flutter: ^2.5.0   # Maps
  camera: ^0.10.5               # Camera
  image_picker: ^1.0.7          # Image selection
  cached_network_image: ^3.3.0  # Image caching
  shimmer: ^3.0.0               # Loading effects
  lottie: ^2.7.0                # Animations
```

### Role-Based Navigation Pattern
```dart
// Redirect based on user role
String getHomeRouteForRole(UserRole role) {
  switch (role) {
    case UserRole.patient:
      return '/patient/home';
    case UserRole.doctor:
      return '/doctor/home';
    case UserRole.pharmacy:
      return '/pharmacy/home';
    case UserRole.lab:
      return '/lab/home';
    case UserRole.hospital:
      return '/hospital/home';
    default:
      return '/guest/home';
  }
}
```
