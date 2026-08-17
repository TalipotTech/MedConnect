import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

/// Global AI Chat Button that can be added to any screen
/// Excludes login and authentication screens
class GlobalAiChatButton extends StatelessWidget {
  const GlobalAiChatButton({super.key});

  @override
  Widget build(BuildContext context) {
    // Get current route (safely)
    String? currentPath;
    try {
      currentPath = GoRouterState.of(context).uri.path;
    } catch (e) {
      // Context not in a GoRoute, hide the button
      return const SizedBox.shrink();
    }
    
    // Don't show on login or splash screens
    if (currentPath == '/login' || 
        currentPath == '/' || 
        currentPath.startsWith('/auth')) {
      return const SizedBox.shrink();
    }

    return FloatingActionButton(
      onPressed: () {
        context.push('/chat');
      },
      backgroundColor: Theme.of(context).primaryColor,
      tooltip: 'Ask AI about medicines',
      child: const Icon(Icons.chat, color: Colors.white),
    );
  }
}

/// Wrapper widget that adds the AI chat button to any screen
class ScreenWithAiChat extends StatelessWidget {
  final Widget child;
  final bool showAiChat;

  const ScreenWithAiChat({
    super.key,
    required this.child,
    this.showAiChat = true,
  });

  @override
  Widget build(BuildContext context) {
    if (!showAiChat) {
      return child;
    }

    return Scaffold(
      body: child,
      floatingActionButton: const GlobalAiChatButton(),
    );
  }
}
