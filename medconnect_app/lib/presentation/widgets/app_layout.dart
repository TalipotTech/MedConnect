import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import 'app_header.dart';
import 'app_footer.dart';
import 'breadcrumbs.dart';
import 'pwa_update_button.dart';

class AppLayout extends StatelessWidget {
  final Widget child;
  final List<BreadcrumbItem>? breadcrumbs;
  final bool showHeader;
  final bool showFooter;
  final bool showBreadcrumbs;
  final bool showAiChat;

  const AppLayout({
    super.key,
    required this.child,
    this.breadcrumbs,
    this.showHeader = true,
    this.showFooter = true,
    this.showBreadcrumbs = true,
    this.showAiChat = true,
  });

  @override
  Widget build(BuildContext context) {
    // Get current route to determine if AI chat should be shown (safely)
    String currentPath = '/';
    try {
      currentPath = GoRouterState.of(context).uri.path;
    } catch (e) {
      // Context not in a GoRoute, default behavior
    }
    
    final shouldShowAiChat = showAiChat && 
        currentPath != '/login' && 
        currentPath != '/' && 
        !currentPath.startsWith('/auth');

    return Scaffold(
      appBar: showHeader ? const AppHeader() : null,
      body: Column(
        children: [
          // PWA Update Button
          const PwaUpdateButton(),
          if (showBreadcrumbs && breadcrumbs != null && breadcrumbs!.isNotEmpty)
            Breadcrumbs(items: breadcrumbs!),
          Expanded(child: child),
          if (showFooter) const AppFooter(),
        ],
      ),
      floatingActionButton: shouldShowAiChat
          ? FloatingActionButton(
              onPressed: () {
                context.push('/chat');
              },
              backgroundColor: Theme.of(context).primaryColor,
              tooltip: 'Ask AI about medicines',
              child: const Icon(Icons.chat, color: Colors.white),
            )
          : null,
    );
  }
}
