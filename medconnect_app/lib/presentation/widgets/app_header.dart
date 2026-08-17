import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/providers/auth_provider.dart';

class AppHeader extends ConsumerWidget implements PreferredSizeWidget {
  const AppHeader({super.key});

  @override
  Size get preferredSize => const Size.fromHeight(kToolbarHeight);

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final authState = ref.watch(authStateProvider);
    final user = authState.user;

    return AppBar(
      title: Row(
        children: [
          Image.asset(
            'assets/images/logo.png',
            height: 32,
            errorBuilder: (context, error, stackTrace) {
              return const Icon(Icons.medical_services, size: 32);
            },
          ),
          const SizedBox(width: 12),
          const Text('Suham.AI'),
          const SizedBox(width: 8),
          Container(
            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
            decoration: BoxDecoration(
              color: Colors.orange.withOpacity(0.2),
              borderRadius: BorderRadius.circular(4),
              border: Border.all(color: Colors.orange, width: 1),
            ),
            child: const Text(
              'v1.0-preview',
              style: TextStyle(
                fontSize: 11,
                color: Colors.orange,
                fontWeight: FontWeight.w500,
              ),
            ),
          ),
        ],
      ),
      actions: [
        // Navigation Menu
        PopupMenuButton<String>(
          icon: const Icon(Icons.menu),
          tooltip: 'Menu',
          onSelected: (value) {
            switch (value) {
              case 'dashboard':
                context.go('/dashboard');
                break;
              case 'new_patient':
                context.go('/patient/create');
                break;
              case 'new_consultation':
                context.go('/patient/select');
                break;
              case 'patients':
                context.go('/patients');
                break;
            }
          },
          itemBuilder: (context) => [
            const PopupMenuItem(
              value: 'dashboard',
              child: ListTile(
                leading: Icon(Icons.dashboard),
                title: Text('Dashboard'),
                contentPadding: EdgeInsets.zero,
              ),
            ),
            const PopupMenuItem(
              value: 'new_patient',
              child: ListTile(
                leading: Icon(Icons.person_add),
                title: Text('New Patient'),
                contentPadding: EdgeInsets.zero,
              ),
            ),
            const PopupMenuItem(
              value: 'new_consultation',
              child: ListTile(
                leading: Icon(Icons.camera_alt),
                title: Text('New Consultation'),
                contentPadding: EdgeInsets.zero,
              ),
            ),
            const PopupMenuItem(
              value: 'patients',
              child: ListTile(
                leading: Icon(Icons.people),
                title: Text('My Patients'),
                contentPadding: EdgeInsets.zero,
              ),
            ),
          ],
        ),
        
        // User Profile
        if (user != null)
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8.0),
            child: PopupMenuButton<String>(
              icon: CircleAvatar(
                backgroundColor: Theme.of(context).colorScheme.primary,
                child: Text(
                  user.phone?.substring(0, 1).toUpperCase() ?? 'U',
                  style: const TextStyle(color: Colors.white),
                ),
              ),
              tooltip: 'User Menu',
              onSelected: (value) async {
                if (value == 'logout') {
                  await ref.read(authStateProvider.notifier).logout();
                  if (context.mounted) {
                    context.go('/login');
                  }
                }
              },
              itemBuilder: (context) => [
                PopupMenuItem(
                  enabled: false,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Dr. ${user.phone}',
                        style: const TextStyle(fontWeight: FontWeight.bold),
                      ),
                      Text(
                        user.role ?? 'User',
                        style: TextStyle(
                          fontSize: 12,
                          color: Colors.grey[600],
                        ),
                      ),
                    ],
                  ),
                ),
                const PopupMenuDivider(),
                const PopupMenuItem(
                  value: 'logout',
                  child: ListTile(
                    leading: Icon(Icons.logout),
                    title: Text('Logout'),
                    contentPadding: EdgeInsets.zero,
                  ),
                ),
              ],
            ),
          ),
      ],
    );
  }
}
