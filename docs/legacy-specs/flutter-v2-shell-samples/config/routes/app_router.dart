import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/enums/user_role.dart';
import '../../providers/auth_provider.dart';

// Feature screens
import '../../features/splash/splash_screen.dart';
import '../../features/onboarding/onboarding_screen.dart';
import '../../features/auth/screens/login_screen.dart';
import '../../features/auth/screens/register_screen.dart';
import '../../features/auth/screens/role_selection_screen.dart';
import '../../features/home/screens/guest_home_screen.dart';

// Dashboard screens
import '../../features/dashboards/patient/screens/patient_home_screen.dart';
import '../../features/dashboards/doctor/screens/doctor_home_screen.dart';
import '../../features/dashboards/pharmacy/screens/pharmacy_home_screen.dart';
import '../../features/dashboards/lab/screens/lab_home_screen.dart';
import '../../features/dashboards/hospital/screens/hospital_home_screen.dart';

// Feature screens
import '../../features/prescription/screens/scan_screen.dart';
import '../../features/prescription/screens/prescription_detail_screen.dart';
import '../../features/appointment/screens/search_doctors_screen.dart';
import '../../features/appointment/screens/book_appointment_screen.dart';
import '../../features/documents/screens/documents_list_screen.dart';
import '../../features/profile/screens/profile_screen.dart';

// Shell layouts
import '../../shared/layouts/patient_shell.dart';
import '../../shared/layouts/doctor_shell.dart';
import '../../shared/layouts/pharmacy_shell.dart';
import '../../shared/layouts/lab_shell.dart';
import '../../shared/layouts/hospital_shell.dart';

/// Route names
class AppRoutes {
  AppRoutes._();
  
  // Initial
  static const String splash = '/';
  static const String onboarding = '/onboarding';
  
  // Auth
  static const String login = '/login';
  static const String register = '/register';
  static const String roleSelection = '/role-selection';
  static const String otpVerification = '/otp-verification';
  
  // Guest
  static const String home = '/home';
  static const String search = '/search';
  
  // Patient Dashboard
  static const String patient = '/patient';
  static const String patientPrescriptions = '/patient/prescriptions';
  static const String patientAppointments = '/patient/appointments';
  static const String patientDocuments = '/patient/documents';
  static const String patientAlerts = '/patient/alerts';
  
  // Doctor Dashboard
  static const String doctor = '/doctor';
  static const String doctorAppointments = '/doctor/appointments';
  static const String doctorPatients = '/doctor/patients';
  static const String doctorSchedule = '/doctor/schedule';
  
  // Pharmacy Dashboard
  static const String pharmacy = '/pharmacy';
  static const String pharmacyScan = '/pharmacy/scan';
  static const String pharmacyHistory = '/pharmacy/history';
  static const String pharmacyInventory = '/pharmacy/inventory';
  
  // Lab Dashboard
  static const String lab = '/lab';
  static const String labBookings = '/lab/bookings';
  static const String labUpload = '/lab/upload';
  static const String labTests = '/lab/tests';
  
  // Hospital Dashboard
  static const String hospital = '/hospital';
  static const String hospitalDoctors = '/hospital/doctors';
  static const String hospitalDepartments = '/hospital/departments';
  
  // Shared Features
  static const String scan = '/scan';
  static const String prescriptionDetail = '/prescription/:id';
  static const String doctorProfile = '/doctor-profile/:id';
  static const String bookAppointment = '/book-appointment/:doctorId';
  static const String profile = '/profile';
  static const String settings = '/settings';
  static const String notifications = '/notifications';
}

/// App Router Provider
final appRouterProvider = Provider<GoRouter>((ref) {
  final authState = ref.watch(authStateProvider);
  
  return GoRouter(
    initialLocation: AppRoutes.splash,
    debugLogDiagnostics: true,
    
    // Refresh when auth state changes
    refreshListenable: GoRouterRefreshStream(ref.read(authStateProvider.notifier).stream),
    
    // Redirect logic
    redirect: (context, state) {
      final isLoggedIn = authState.isLoggedIn;
      final isOnboarded = authState.isOnboarded;
      final userRole = authState.userRole;
      
      final isAuthRoute = state.matchedLocation == AppRoutes.login ||
                          state.matchedLocation == AppRoutes.register ||
                          state.matchedLocation == AppRoutes.roleSelection;
      
      final isSplash = state.matchedLocation == AppRoutes.splash;
      final isOnboarding = state.matchedLocation == AppRoutes.onboarding;
      
      // Allow splash to handle initial routing
      if (isSplash) return null;
      
      // First time user - show onboarding
      if (!isOnboarded && !isOnboarding && !isAuthRoute) {
        return AppRoutes.onboarding;
      }
      
      // Logged in user trying to access auth routes
      if (isLoggedIn && isAuthRoute) {
        return userRole.homeRoute;
      }
      
      // Non-logged in user trying to access protected routes
      final protectedPrefixes = ['/patient', '/doctor', '/pharmacy', '/lab', '/hospital'];
      final isProtectedRoute = protectedPrefixes.any((p) => state.matchedLocation.startsWith(p));
      
      if (!isLoggedIn && isProtectedRoute) {
        return AppRoutes.login;
      }
      
      return null;
    },
    
    routes: [
      // Splash
      GoRoute(
        path: AppRoutes.splash,
        builder: (context, state) => const SplashScreen(),
      ),
      
      // Onboarding
      GoRoute(
        path: AppRoutes.onboarding,
        builder: (context, state) => const OnboardingScreen(),
      ),
      
      // Auth Routes
      GoRoute(
        path: AppRoutes.login,
        builder: (context, state) => const LoginScreen(),
      ),
      GoRoute(
        path: AppRoutes.register,
        builder: (context, state) => const RegisterScreen(),
      ),
      GoRoute(
        path: AppRoutes.roleSelection,
        builder: (context, state) => const RoleSelectionScreen(),
      ),
      
      // Guest Home
      GoRoute(
        path: AppRoutes.home,
        builder: (context, state) => const GuestHomeScreen(),
      ),
      
      // Patient Dashboard (with shell for bottom nav)
      ShellRoute(
        builder: (context, state, child) => PatientShell(child: child),
        routes: [
          GoRoute(
            path: AppRoutes.patient,
            builder: (context, state) => const PatientHomeScreen(),
          ),
          GoRoute(
            path: AppRoutes.patientPrescriptions,
            builder: (context, state) => const PatientPrescriptionsScreen(),
          ),
          GoRoute(
            path: AppRoutes.patientAppointments,
            builder: (context, state) => const PatientAppointmentsScreen(),
          ),
          GoRoute(
            path: AppRoutes.patientDocuments,
            builder: (context, state) => const DocumentsListScreen(),
          ),
        ],
      ),
      
      // Doctor Dashboard
      ShellRoute(
        builder: (context, state, child) => DoctorShell(child: child),
        routes: [
          GoRoute(
            path: AppRoutes.doctor,
            builder: (context, state) => const DoctorHomeScreen(),
          ),
          GoRoute(
            path: AppRoutes.doctorAppointments,
            builder: (context, state) => const DoctorAppointmentsScreen(),
          ),
          GoRoute(
            path: AppRoutes.doctorPatients,
            builder: (context, state) => const DoctorPatientsScreen(),
          ),
          GoRoute(
            path: AppRoutes.doctorSchedule,
            builder: (context, state) => const DoctorScheduleScreen(),
          ),
        ],
      ),
      
      // Pharmacy Dashboard
      ShellRoute(
        builder: (context, state, child) => PharmacyShell(child: child),
        routes: [
          GoRoute(
            path: AppRoutes.pharmacy,
            builder: (context, state) => const PharmacyHomeScreen(),
          ),
          GoRoute(
            path: AppRoutes.pharmacyScan,
            builder: (context, state) => const ScanScreen(),
          ),
          GoRoute(
            path: AppRoutes.pharmacyHistory,
            builder: (context, state) => const PharmacyHistoryScreen(),
          ),
          GoRoute(
            path: AppRoutes.pharmacyInventory,
            builder: (context, state) => const PharmacyInventoryScreen(),
          ),
        ],
      ),
      
      // Lab Dashboard
      ShellRoute(
        builder: (context, state, child) => LabShell(child: child),
        routes: [
          GoRoute(
            path: AppRoutes.lab,
            builder: (context, state) => const LabHomeScreen(),
          ),
          GoRoute(
            path: AppRoutes.labBookings,
            builder: (context, state) => const LabBookingsScreen(),
          ),
          GoRoute(
            path: AppRoutes.labUpload,
            builder: (context, state) => const LabUploadScreen(),
          ),
          GoRoute(
            path: AppRoutes.labTests,
            builder: (context, state) => const LabTestsScreen(),
          ),
        ],
      ),
      
      // Hospital Dashboard
      ShellRoute(
        builder: (context, state, child) => HospitalShell(child: child),
        routes: [
          GoRoute(
            path: AppRoutes.hospital,
            builder: (context, state) => const HospitalHomeScreen(),
          ),
          GoRoute(
            path: AppRoutes.hospitalDoctors,
            builder: (context, state) => const HospitalDoctorsScreen(),
          ),
          GoRoute(
            path: AppRoutes.hospitalDepartments,
            builder: (context, state) => const HospitalDepartmentsScreen(),
          ),
        ],
      ),
      
      // Shared Feature Routes (outside shell)
      GoRoute(
        path: AppRoutes.scan,
        builder: (context, state) => const ScanScreen(),
      ),
      GoRoute(
        path: AppRoutes.prescriptionDetail,
        builder: (context, state) {
          final id = state.pathParameters['id']!;
          return PrescriptionDetailScreen(prescriptionId: id);
        },
      ),
      GoRoute(
        path: AppRoutes.search,
        builder: (context, state) => const SearchDoctorsScreen(),
      ),
      GoRoute(
        path: AppRoutes.bookAppointment,
        builder: (context, state) {
          final doctorId = state.pathParameters['doctorId']!;
          return BookAppointmentScreen(doctorId: doctorId);
        },
      ),
      GoRoute(
        path: AppRoutes.profile,
        builder: (context, state) => const ProfileScreen(),
      ),
    ],
    
    // Error page
    errorBuilder: (context, state) => Scaffold(
      body: Center(
        child: Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            const Icon(Icons.error_outline, size: 64, color: Colors.red),
            const SizedBox(height: 16),
            Text('Page not found: ${state.matchedLocation}'),
            const SizedBox(height: 16),
            ElevatedButton(
              onPressed: () => context.go(AppRoutes.home),
              child: const Text('Go Home'),
            ),
          ],
        ),
      ),
    ),
  );
});

/// Stream helper for GoRouter refresh
class GoRouterRefreshStream extends ChangeNotifier {
  GoRouterRefreshStream(Stream<dynamic> stream) {
    notifyListeners();
    _subscription = stream.listen((_) => notifyListeners());
  }

  late final StreamSubscription<dynamic> _subscription;

  @override
  void dispose() {
    _subscription.cancel();
    super.dispose();
  }
}

// Placeholder screens (will be replaced with actual implementations)
class PatientPrescriptionsScreen extends StatelessWidget {
  const PatientPrescriptionsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Prescriptions')));
}

class PatientAppointmentsScreen extends StatelessWidget {
  const PatientAppointmentsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Appointments')));
}

class DoctorAppointmentsScreen extends StatelessWidget {
  const DoctorAppointmentsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Doctor Appointments')));
}

class DoctorPatientsScreen extends StatelessWidget {
  const DoctorPatientsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Patients')));
}

class DoctorScheduleScreen extends StatelessWidget {
  const DoctorScheduleScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Schedule')));
}

class PharmacyHistoryScreen extends StatelessWidget {
  const PharmacyHistoryScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('History')));
}

class PharmacyInventoryScreen extends StatelessWidget {
  const PharmacyInventoryScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Inventory')));
}

class LabBookingsScreen extends StatelessWidget {
  const LabBookingsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Bookings')));
}

class LabUploadScreen extends StatelessWidget {
  const LabUploadScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Upload Results')));
}

class LabTestsScreen extends StatelessWidget {
  const LabTestsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Test Catalog')));
}

class HospitalDoctorsScreen extends StatelessWidget {
  const HospitalDoctorsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Doctors Management')));
}

class HospitalDepartmentsScreen extends StatelessWidget {
  const HospitalDepartmentsScreen({super.key});
  @override
  Widget build(BuildContext context) => const Scaffold(body: Center(child: Text('Departments')));
}
