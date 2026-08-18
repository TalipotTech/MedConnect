import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../config/theme/app_colors.dart';
import '../../config/routes/app_router.dart';

/// Patient Shell - Bottom navigation wrapper for patient screens
class PatientShell extends StatelessWidget {
  final Widget child;

  const PatientShell({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: child,
      bottomNavigationBar: const PatientBottomNav(),
    );
  }
}

/// Patient Bottom Navigation
class PatientBottomNav extends StatelessWidget {
  const PatientBottomNav({super.key});

  int _calculateSelectedIndex(BuildContext context) {
    final String location = GoRouterState.of(context).matchedLocation;
    if (location.startsWith(AppRoutes.patient) && location == AppRoutes.patient) {
      return 0;
    }
    if (location.startsWith(AppRoutes.search)) {
      return 1;
    }
    if (location.startsWith(AppRoutes.scan)) {
      return 2;
    }
    if (location.startsWith(AppRoutes.patientDocuments)) {
      return 3;
    }
    if (location.startsWith(AppRoutes.profile)) {
      return 4;
    }
    return 0;
  }

  void _onItemTapped(BuildContext context, int index) {
    switch (index) {
      case 0:
        context.go(AppRoutes.patient);
        break;
      case 1:
        context.push(AppRoutes.search);
        break;
      case 2:
        context.push(AppRoutes.scan);
        break;
      case 3:
        context.go(AppRoutes.patientDocuments);
        break;
      case 4:
        context.push(AppRoutes.profile);
        break;
    }
  }

  @override
  Widget build(BuildContext context) {
    final selectedIndex = _calculateSelectedIndex(context);

    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        boxShadow: [
          BoxShadow(
            color: Colors.black.withOpacity(0.05),
            blurRadius: 10,
            offset: const Offset(0, -5),
          ),
        ],
      ),
      child: SafeArea(
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceAround,
            children: [
              _NavItem(
                icon: Icons.home_outlined,
                selectedIcon: Icons.home,
                label: 'Home',
                isSelected: selectedIndex == 0,
                onTap: () => _onItemTapped(context, 0),
              ),
              _NavItem(
                icon: Icons.search,
                selectedIcon: Icons.search,
                label: 'Search',
                isSelected: selectedIndex == 1,
                onTap: () => _onItemTapped(context, 1),
              ),
              // Center Scan Button
              _ScanButton(
                isSelected: selectedIndex == 2,
                onTap: () => _onItemTapped(context, 2),
              ),
              _NavItem(
                icon: Icons.folder_outlined,
                selectedIcon: Icons.folder,
                label: 'Documents',
                isSelected: selectedIndex == 3,
                onTap: () => _onItemTapped(context, 3),
              ),
              _NavItem(
                icon: Icons.person_outline,
                selectedIcon: Icons.person,
                label: 'Profile',
                isSelected: selectedIndex == 4,
                onTap: () => _onItemTapped(context, 4),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _NavItem extends StatelessWidget {
  final IconData icon;
  final IconData selectedIcon;
  final String label;
  final bool isSelected;
  final VoidCallback onTap;

  const _NavItem({
    required this.icon,
    required this.selectedIcon,
    required this.label,
    required this.isSelected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(12),
      child: Padding(
        padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(
              isSelected ? selectedIcon : icon,
              color: isSelected ? AppColors.primaryBlue : AppColors.textMuted,
              size: 24,
            ),
            const SizedBox(height: 4),
            Text(
              label,
              style: TextStyle(
                fontSize: 11,
                fontWeight: isSelected ? FontWeight.w600 : FontWeight.w500,
                color: isSelected ? AppColors.primaryBlue : AppColors.textMuted,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _ScanButton extends StatelessWidget {
  final bool isSelected;
  final VoidCallback onTap;

  const _ScanButton({
    required this.isSelected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        width: 64,
        height: 64,
        margin: const EdgeInsets.symmetric(horizontal: 4),
        decoration: BoxDecoration(
          gradient: AppColors.primaryGradient,
          borderRadius: BorderRadius.circular(20),
          boxShadow: [
            BoxShadow(
              color: AppColors.primaryBlue.withOpacity(0.4),
              blurRadius: 12,
              offset: const Offset(0, 4),
            ),
          ],
        ),
        child: const Column(
          mainAxisAlignment: MainAxisAlignment.center,
          children: [
            Icon(Icons.qr_code_scanner, color: Colors.white, size: 28),
            Text(
              'Scan',
              style: TextStyle(
                color: Colors.white,
                fontSize: 10,
                fontWeight: FontWeight.w600,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

// ============================================
// OTHER ROLE SHELLS
// ============================================

/// Doctor Shell
class DoctorShell extends StatelessWidget {
  final Widget child;

  const DoctorShell({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: child,
      bottomNavigationBar: _RoleBottomNav(
        items: const [
          _BottomNavItem(Icons.home_outlined, Icons.home, 'Home'),
          _BottomNavItem(Icons.calendar_today_outlined, Icons.calendar_today, 'Appointments'),
          _BottomNavItem(Icons.people_outline, Icons.people, 'Patients'),
          _BottomNavItem(Icons.schedule_outlined, Icons.schedule, 'Schedule'),
          _BottomNavItem(Icons.person_outline, Icons.person, 'Profile'),
        ],
        routes: const [
          AppRoutes.doctor,
          AppRoutes.doctorAppointments,
          AppRoutes.doctorPatients,
          AppRoutes.doctorSchedule,
          AppRoutes.profile,
        ],
        color: AppColors.doctorColor,
      ),
    );
  }
}

/// Pharmacy Shell
class PharmacyShell extends StatelessWidget {
  final Widget child;

  const PharmacyShell({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: child,
      bottomNavigationBar: _RoleBottomNav(
        items: const [
          _BottomNavItem(Icons.home_outlined, Icons.home, 'Home'),
          _BottomNavItem(Icons.qr_code_scanner, Icons.qr_code_scanner, 'Scan'),
          _BottomNavItem(Icons.history_outlined, Icons.history, 'History'),
          _BottomNavItem(Icons.inventory_2_outlined, Icons.inventory_2, 'Inventory'),
          _BottomNavItem(Icons.person_outline, Icons.person, 'Profile'),
        ],
        routes: const [
          AppRoutes.pharmacy,
          AppRoutes.pharmacyScan,
          AppRoutes.pharmacyHistory,
          AppRoutes.pharmacyInventory,
          AppRoutes.profile,
        ],
        color: AppColors.pharmacyColor,
        hasCenterButton: true,
        centerIndex: 1,
      ),
    );
  }
}

/// Lab Shell
class LabShell extends StatelessWidget {
  final Widget child;

  const LabShell({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: child,
      bottomNavigationBar: _RoleBottomNav(
        items: const [
          _BottomNavItem(Icons.home_outlined, Icons.home, 'Home'),
          _BottomNavItem(Icons.event_note_outlined, Icons.event_note, 'Bookings'),
          _BottomNavItem(Icons.upload_outlined, Icons.upload, 'Upload'),
          _BottomNavItem(Icons.science_outlined, Icons.science, 'Tests'),
          _BottomNavItem(Icons.person_outline, Icons.person, 'Profile'),
        ],
        routes: const [
          AppRoutes.lab,
          AppRoutes.labBookings,
          AppRoutes.labUpload,
          AppRoutes.labTests,
          AppRoutes.profile,
        ],
        color: AppColors.labColor,
      ),
    );
  }
}

/// Hospital Shell
class HospitalShell extends StatelessWidget {
  final Widget child;

  const HospitalShell({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: child,
      bottomNavigationBar: _RoleBottomNav(
        items: const [
          _BottomNavItem(Icons.home_outlined, Icons.home, 'Home'),
          _BottomNavItem(Icons.medical_services_outlined, Icons.medical_services, 'Doctors'),
          _BottomNavItem(Icons.calendar_today_outlined, Icons.calendar_today, 'Appointments'),
          _BottomNavItem(Icons.apartment_outlined, Icons.apartment, 'Departments'),
          _BottomNavItem(Icons.settings_outlined, Icons.settings, 'Settings'),
        ],
        routes: const [
          AppRoutes.hospital,
          AppRoutes.hospitalDoctors,
          AppRoutes.doctorAppointments,
          AppRoutes.hospitalDepartments,
          AppRoutes.profile,
        ],
        color: AppColors.hospitalColor,
      ),
    );
  }
}

// ============================================
// GENERIC ROLE BOTTOM NAV
// ============================================

class _BottomNavItem {
  final IconData icon;
  final IconData selectedIcon;
  final String label;

  const _BottomNavItem(this.icon, this.selectedIcon, this.label);
}

class _RoleBottomNav extends StatelessWidget {
  final List<_BottomNavItem> items;
  final List<String> routes;
  final Color color;
  final bool hasCenterButton;
  final int centerIndex;

  const _RoleBottomNav({
    required this.items,
    required this.routes,
    required this.color,
    this.hasCenterButton = false,
    this.centerIndex = 2,
  });

  int _calculateSelectedIndex(BuildContext context) {
    final String location = GoRouterState.of(context).matchedLocation;
    for (int i = 0; i < routes.length; i++) {
      if (location.startsWith(routes[i])) {
        return i;
      }
    }
    return 0;
  }

  @override
  Widget build(BuildContext context) {
    final selectedIndex = _calculateSelectedIndex(context);

    return Container(
      decoration: BoxDecoration(
        color: Colors.white,
        boxShadow: [
          BoxShadow(
            color: Colors.black.withOpacity(0.05),
            blurRadius: 10,
            offset: const Offset(0, -5),
          ),
        ],
      ),
      child: SafeArea(
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 8),
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceAround,
            children: List.generate(items.length, (index) {
              final item = items[index];
              final isSelected = selectedIndex == index;

              if (hasCenterButton && index == centerIndex) {
                return GestureDetector(
                  onTap: () => context.push(routes[index]),
                  child: Container(
                    width: 56,
                    height: 56,
                    decoration: BoxDecoration(
                      color: color,
                      borderRadius: BorderRadius.circular(16),
                      boxShadow: [
                        BoxShadow(
                          color: color.withOpacity(0.4),
                          blurRadius: 8,
                          offset: const Offset(0, 4),
                        ),
                      ],
                    ),
                    child: Icon(
                      item.selectedIcon,
                      color: Colors.white,
                      size: 24,
                    ),
                  ),
                );
              }

              return InkWell(
                onTap: () => context.go(routes[index]),
                borderRadius: BorderRadius.circular(12),
                child: Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Icon(
                        isSelected ? item.selectedIcon : item.icon,
                        color: isSelected ? color : AppColors.textMuted,
                        size: 24,
                      ),
                      const SizedBox(height: 4),
                      Text(
                        item.label,
                        style: TextStyle(
                          fontSize: 10,
                          fontWeight: isSelected ? FontWeight.w600 : FontWeight.w500,
                          color: isSelected ? color : AppColors.textMuted,
                        ),
                      ),
                    ],
                  ),
                ),
              );
            }),
          ),
        ),
      ),
    );
  }
}
