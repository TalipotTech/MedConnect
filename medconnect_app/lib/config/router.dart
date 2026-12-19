import 'package:flutter/foundation.dart';
import 'package:go_router/go_router.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../presentation/screens/splash_screen.dart';
import '../presentation/screens/login_screen.dart';
import '../presentation/screens/dashboard_screen.dart';
import '../presentation/screens/doctor/doctor_dashboard_screen.dart';
import '../presentation/screens/pharmacy_dashboard_screen.dart';
import '../presentation/screens/lab_dashboard_screen.dart';
import '../presentation/screens/patient_dashboard_screen.dart';
import '../presentation/screens/create_patient_screen.dart';
import '../presentation/screens/select_patient_screen.dart';
import '../presentation/screens/patient_list_screen.dart';
import '../presentation/screens/consultation_capture_screen.dart';
import '../presentation/screens/consultation_detail_screen.dart';
import '../presentation/screens/scanned_prescription_view_screen.dart';
import '../presentation/screens/pharmacy_prescription_list_screen.dart';
import '../presentation/screens/enhanced_consultation_capture_screen.dart';
import '../presentation/screens/diagnosis_suggestions_screen.dart';
import '../presentation/screens/diagnosis_comparison_screen.dart';
import '../presentation/screens/doctor/prescription/doctor_prescription_scan_screen.dart';
import '../presentation/screens/doctor/prescription/doctor_prescription_view_screen.dart';
import '../presentation/screens/admin/error_log_screen.dart';
import '../presentation/screens/enhanced_medicine_detail_screen.dart';
import '../screens/provider_scan_screen.dart';
import '../screens/patient_scan_screen.dart';
import '../screens/medicine_info_screen.dart';
import '../screens/medicine_chat_screen.dart';
import '../data/repositories/auth_repository.dart';
import '../core/providers/auth_provider.dart';
import '../presentation/screens/prescription_scan_screen.dart';
import '../core/services/navigation_observer.dart';
import '../core/services/app_logger.dart';
import '../presentation/screens/prescription_compare_screen.dart';
import '../presentation/screens/doctor/patient_lookup_screen.dart';

final routerProvider = Provider<GoRouter>((ref) {
  final authRepository = AuthRepository();
  final logger = AppLogger();

  // Re-run the redirect when the session settles (login, logout, or a stored
  // token restored/rejected via /auth/profile), so a rejected session on a
  // protected screen lands on /login. Listening also starts the restore at launch.
  final authRefresh = ValueNotifier<int>(0);
  ref.listen<AuthState>(authStateProvider, (prev, next) {
    if (next.isLoading) return;
    if (prev == null ||
        prev.isLoading ||
        prev.isAuthenticated != next.isAuthenticated) {
      authRefresh.value++;
    }
  });
  ref.onDispose(authRefresh.dispose);

  return GoRouter(
    initialLocation: '/',
    refreshListenable: authRefresh,
    observers: [appNavigationObserver],
    debugLogDiagnostics: true,
    errorBuilder: (context, state) {
      logger.warning('🚫 Router Error: ${state.error}');
      return const LoginScreen();
    },
    redirect: (context, state) async {
      // Never let a failure here (storage, network) leave the app on a blank
      // screen: go_router 12 does not catch errors thrown by redirect.
      try {
        logger.logEvent(
          className: 'GoRouter',
          event: 'Redirect Check',
          detail: state.matchedLocation,
          data: {'fullPath': state.fullPath, 'pathParams': state.pathParameters},
        );
      
        final isLoggedIn = await authRepository.isLoggedIn();
        final isGoingToLogin = state.matchedLocation == '/login';
        final isGoingToSplash = state.matchedLocation == '/';
      
        // If not logged in and not going to login/splash, redirect to login
        if (!isLoggedIn && !isGoingToLogin && !isGoingToSplash) {
          logger.logNavigation(from: state.matchedLocation, to: '/login', screenClass: 'LoginScreen');
          return '/login';
        }
      
        // If logged in and going to splash or login, redirect to role-based dashboard
        if (isLoggedIn && (isGoingToSplash || isGoingToLogin)) {
          // Restore the user from the stored token (GET /auth/profile). Null means
          // the session was rejected (401 after refresh) or the API is unreachable:
          // show the login screen instead of a dashboard.
          final user = await ref.read(authStateProvider.notifier).restoreSession();
          if (user == null) {
            return isGoingToLogin ? null : '/login';
          }
          return _dashboardForRole(user.role);
        }
      
        // '/dashboard' is the admin dashboard. The Dashboard links in the
        // header, footer and breadcrumbs all point there, so send every other
        // role to its own home (the doctor's has the patient search box).
        if (isLoggedIn && state.matchedLocation == '/dashboard') {
          final user = ref.read(authStateProvider).user ??
              await ref.read(authStateProvider.notifier).restoreSession();
          if (user == null) return '/login';
          final home = _dashboardForRole(user.role);
          return home == '/dashboard' ? null : home;
        }

        return null; // No redirect needed
      } catch (e) {
        logger.warning('🚫 Redirect failed: $e');
        return state.matchedLocation == '/login' ? null : '/login';
      }
    },
    routes: [
      GoRoute(
        path: '/',
        builder: (context, state) => const SplashScreen(),
      ),
      GoRoute(
        path: '/login',
        builder: (context, state) => const LoginScreen(),
      ),
      GoRoute(
        path: '/dashboard',
        builder: (context, state) => const DashboardScreen(), // Admin dashboard with all features
      ),
      GoRoute(
        path: '/admin/error-logs',
        builder: (context, state) => const ErrorLogScreen(),
      ),
      GoRoute(
        path: '/doctor-dashboard',
        builder: (context, state) => const DoctorDashboardScreen(),
      ),
      GoRoute(
        path: '/pharmacy-dashboard',
        builder: (context, state) => const PharmacyDashboardScreen(),
      ),
      GoRoute(
        path: '/lab-dashboard',
        builder: (context, state) => const LabDashboardScreen(),
      ),
      GoRoute(
        path: '/patient-dashboard',
        builder: (context, state) => const PatientDashboardScreen(),
      ),
      GoRoute(
        path: '/patient/create',
        builder: (context, state) => CreatePatientScreen(args: state.extra as CreatePatientArgs?),
      ),
      GoRoute(
        path: '/doctor/patient-lookup',
        builder: (context, state) => PatientLookupScreen(initialPhone: state.extra as String?),
      ),
      GoRoute(
        path: '/patient/select',
        builder: (context, state) => const SelectPatientScreen(),
      ),
      GoRoute(
        path: '/patients',
        builder: (context, state) => const PatientListScreen(),
      ),
      GoRoute(
        path: '/prescriptions/list',
        builder: (context, state) => const PharmacyPrescriptionListScreen(),
      ),
      GoRoute(
        path: '/consultation/capture/:patientId',
        builder: (context, state) {
          final patientId = int.parse(state.pathParameters['patientId']!);
          return ConsultationCaptureScreen(patientId: patientId);
        },
      ),
      GoRoute(
        path: '/consultation/details/:id',
        builder: (context, state) {
          final id = int.parse(state.pathParameters['id']!);
          return ConsultationDetailScreen(consultationId: id);
        },
      ),
      // AI Diagnosis Routes
      GoRoute(
        path: '/consultation/enhanced-capture/:patientId/:consultationId',
        builder: (context, state) {
          final patientId = int.parse(state.pathParameters['patientId']!);
          final consultationId = int.parse(state.pathParameters['consultationId']!);
          return EnhancedConsultationCaptureScreen(
            patientId: patientId,
            consultationId: consultationId,
          );
        },
      ),
      GoRoute(
        path: '/diagnosis/suggestions/:sessionId/:versionNumber',
        builder: (context, state) {
          final sessionId = int.parse(state.pathParameters['sessionId']!);
          final versionNumber = int.parse(state.pathParameters['versionNumber']!);
          return DiagnosisSuggestionsScreen(
            sessionId: sessionId,
            versionNumber: versionNumber,
          );
        },
      ),
      // Dual-model AI comparison route
      GoRoute(
        path: '/diagnosis/comparison/:versionId',
        builder: (context, state) {
          final versionId = int.parse(state.pathParameters['versionId']!);
          return DiagnosisComparisonScreen(versionId: versionId);
        },
      ),
      // Phase 2: Prescription Scanning Routes
      GoRoute(
        path: '/prescription/provider-scan',
        builder: (context, state) {
          // MVP: Use default provider ID and name
          final providerId = state.uri.queryParameters['providerId'] ?? 'provider-mvp';
          final providerName = state.uri.queryParameters['providerName'] ?? 'MVP Provider';
          return ProviderScanScreen(
            providerId: providerId,
            providerName: providerName,
          );
        },
      ),
      GoRoute(
        path: '/prescription/patient-scan',
        builder: (context, state) {
          // MVP: Default values - screen will fetch actual auth data
          return const PatientScanScreen(
            patientId: 1, // Default, screen will override with real auth
            token: '', // Screen will fetch actual token
          );
        },
      ),
      GoRoute(
        path: '/prescription/view/:id',
        builder: (context, state) {
          final id = state.pathParameters['id']!;
          return ScannedPrescriptionViewScreen(prescriptionId: id);
        },
      ),
      GoRoute(
        path: '/prescription/compare/:firstId/:secondId',
        builder: (context, state) => PrescriptionCompareScreen(
          firstId: state.pathParameters['firstId']!,
          secondId: state.pathParameters['secondId']!,
        ),
      ),
      GoRoute(
        path: '/prescription/medicine-info/:medicineName',
        builder: (context, state) {
          final medicineName = state.pathParameters['medicineName']!;
          return MedicineInfoScreen(medicineName: medicineName);
        },
      ),
      GoRoute(
        path: '/prescription/chat',
        builder: (context, state) {
          final extra = state.extra as Map<String, dynamic>?;
          return MedicineChatScreen(
            userId: 1, // Default, screen will override with real auth
            token: '', // Screen will fetch actual token
            prescriptionId: extra?['prescriptionId'],
          );
        },
      ),
      GoRoute(
        path: '/chat',
        builder: (context, state) {
          final extra = state.extra as Map<String, dynamic>?;
          return MedicineChatScreen(
            userId: 1, // Default, screen will override with real auth
            token: '', // Screen will fetch actual token
            prescriptionId: extra?['prescriptionId'],
            medicineNames: extra?['medicineNames'] as List<String>?,
          );
        },
      ),
      // Doctor-specific prescription routes (organized separately)
      GoRoute(
        path: '/doctor-prescription-scan/:patientId',
        builder: (context, state) {
          final patientId = int.parse(state.pathParameters['patientId']!);
          final consultationId = state.uri.queryParameters['consultationId'];
          final doctorId = state.uri.queryParameters['doctorId'];
          return DoctorPrescriptionScanScreen(
            patientId: patientId,
            consultationId: consultationId != null ? int.parse(consultationId) : null,
          );
          // return PrescriptionScanScreen(
          //   patientId: patientId,
          //   consultationId: consultationId != null ? int.parse(consultationId) : null,
          //   doctorId: doctorId != null ? int.parse(doctorId) : 0, // Placeholder, to be replaced with actual auth data
          // );
        },
      ),
      GoRoute(
        path: '/doctor-prescription-view/:prescriptionId',
        builder: (context, state) {
          final prescriptionId = state.pathParameters['prescriptionId']!;
          return DoctorPrescriptionViewScreen(prescriptionId: prescriptionId);
        },
      ),
      GoRoute(
        path: '/enhanced-medicine-detail',
        builder: (context, state) {
          final extra = state.extra as Map<String, dynamic>?;
          final medicineName = extra?['medicineName'] as String? ?? '';
          final patientAge = extra?['patientAge'] as int?;
          return EnhancedMedicineDetailScreen(
            medicineName: medicineName,
            patientAge: patientAge,
          );
        },
      ),
    ],
  );
});

/// The home screen for a role. Admins (and unknown roles) get '/dashboard'.
String _dashboardForRole(String role) {
  switch (role.toLowerCase()) {
    case 'doctor':
      return '/doctor-dashboard';
    case 'pharmacy':
    case 'pharmacist':
      return '/pharmacy-dashboard';
    case 'lab':
      return '/lab-dashboard';
    case 'patient':
      return '/patient-dashboard';
    default:
      return '/dashboard';
  }
}
