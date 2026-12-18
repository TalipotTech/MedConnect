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
    final isSignedIn = authState.isAuthenticated && user != null;

    return AppBar(
      // Scale the brand down on narrow phones (back arrow + menu + account icon)
      title: FittedBox(
        fit: BoxFit.scaleDown,
        alignment: Alignment.centerLeft,
        child: Row(
          mainAxisSize: MainAxisSize.min,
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
              case 'login':
                context.go('/login');
                break;
              case 'logout':
                confirmAndLogout(context, ref);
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
            const PopupMenuDivider(),
            if (isSignedIn)
              const PopupMenuItem(
                value: 'logout',
                child: ListTile(
                  leading: Icon(Icons.logout),
                  title: Text('Logout'),
                  contentPadding: EdgeInsets.zero,
                ),
              )
            else
              const PopupMenuItem(
                value: 'login',
                child: ListTile(
                  leading: Icon(Icons.login),
                  title: Text('Login'),
                  contentPadding: EdgeInsets.zero,
                ),
              ),
          ],
        ),
        
        // User Profile
        if (isSignedIn)
          Padding(
            padding: const EdgeInsets.only(right: 4.0),
            child: PopupMenuButton<String>(
              icon: CircleAvatar(
                radius: 16,
                backgroundColor: Theme.of(context).colorScheme.primary,
                child: const Icon(Icons.person, size: 20, color: Colors.white),
              ),
              tooltip: 'Account',
              onSelected: (value) {
                if (value == 'logout') {
                  confirmAndLogout(context, ref);
                }
              },
              itemBuilder: (context) => [
                PopupMenuItem(
                  enabled: false,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        user.phone,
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
          )
        else if (!authState.isLoading)
          IconButton(
            icon: const Icon(Icons.login),
            tooltip: 'Login',
            onPressed: () => context.go('/login'),
          ),
      ],
    );
  }
}

/// Asks for confirmation, then signs out: calls the API logout (a failure does
/// not block it), clears the stored tokens and auth state, and goes to /login
/// (`go` replaces the stack, and the router redirects protected routes to /login
/// once the token is gone, so Back can't reopen them).
Future<void> confirmAndLogout(BuildContext context, WidgetRef ref) async {
  final confirmed = await showDialog<bool>(
    context: context,
    builder: (dialogContext) => AlertDialog(
      title: const Text('Log out?'),
      content: const Text('You will need to log in again to use the app.'),
      actions: [
        TextButton(
          onPressed: () => Navigator.of(dialogContext).pop(false),
          child: const Text('Cancel'),
        ),
        FilledButton(
          onPressed: () => Navigator.of(dialogContext).pop(true),
          child: const Text('Log out'),
        ),
      ],
    ),
  );
  if (confirmed != true || !context.mounted) return;

  final router = GoRouter.of(context);
  await ref.read(authStateProvider.notifier).logout();
  router.go('/login');
}
