import 'package:flutter/material.dart';
import 'package:flutter/foundation.dart';
import '../../core/services/pwa_update_service.dart';

/// A persistent button that allows users to manually force refresh the app
class ForceRefreshButton extends StatefulWidget {
  const ForceRefreshButton({super.key});

  @override
  State<ForceRefreshButton> createState() => _ForceRefreshButtonState();
}

class _ForceRefreshButtonState extends State<ForceRefreshButton> {
  bool _isRefreshing = false;

  Future<void> _forceRefresh() async {
    if (!kIsWeb) return;

    setState(() {
      _isRefreshing = true;
    });

    try {
      final updateService = PwaUpdateService();
      await updateService.forceUpdate();
    } catch (e) {
      if (mounted) {
        setState(() {
          _isRefreshing = false;
        });
        
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Refresh failed: $e'),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 2),
          ),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    if (!kIsWeb) {
      return const SizedBox.shrink();
    }

    return Positioned(
      bottom: 24,
      right: 24,
      child: Tooltip(
        message: 'Force refresh to load latest version',
        child: FloatingActionButton.extended(
          onPressed: _isRefreshing ? null : _forceRefresh,
          backgroundColor: Colors.orange.shade700,
          icon: _isRefreshing
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    valueColor: AlwaysStoppedAnimation<Color>(Colors.white),
                  ),
                )
              : const Icon(Icons.refresh, color: Colors.white),
          label: Text(
            _isRefreshing ? 'Refreshing...' : 'Force Refresh',
            style: const TextStyle(
              color: Colors.white,
              fontWeight: FontWeight.bold,
            ),
          ),
        ),
      ),
    );
  }
}
