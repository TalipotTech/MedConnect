import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

class BreadcrumbItem {
  final String label;
  final String? route;
  final IconData? icon;

  const BreadcrumbItem({
    required this.label,
    this.route,
    this.icon,
  });
}

class Breadcrumbs extends StatelessWidget {
  final List<BreadcrumbItem> items;

  const Breadcrumbs({
    super.key,
    required this.items,
  });

  @override
  Widget build(BuildContext context) {
    if (items.isEmpty) {
      return const SizedBox.shrink();
    }

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
      decoration: BoxDecoration(
        color: Colors.grey[100],
        border: Border(
          bottom: BorderSide(color: Colors.grey[300]!),
        ),
      ),
      child: Row(
        children: [
          Expanded(
            child: SingleChildScrollView(
              scrollDirection: Axis.horizontal,
              child: Row(
                children: _buildBreadcrumbItems(context),
              ),
            ),
          ),
        ],
      ),
    );
  }

  List<Widget> _buildBreadcrumbItems(BuildContext context) {
    final List<Widget> widgets = [];

    for (int i = 0; i < items.length; i++) {
      final item = items[i];
      final isLast = i == items.length - 1;

      // Add icon if present
      if (item.icon != null) {
        widgets.add(
          Icon(
            item.icon,
            size: 16,
            color: isLast ? Theme.of(context).primaryColor : Colors.grey[600],
          ),
        );
        widgets.add(const SizedBox(width: 4));
      }

      // Add breadcrumb text
      if (item.route != null && !isLast) {
        widgets.add(
          InkWell(
            onTap: () => context.go(item.route!),
            child: Text(
              item.label,
              style: TextStyle(
                color: Colors.blue[700],
                decoration: TextDecoration.underline,
              ),
            ),
          ),
        );
      } else {
        widgets.add(
          Text(
            item.label,
            style: TextStyle(
              color: isLast ? Theme.of(context).primaryColor : Colors.grey[600],
              fontWeight: isLast ? FontWeight.bold : FontWeight.normal,
            ),
          ),
        );
      }

      // Add separator
      if (!isLast) {
        widgets.add(
          Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8),
            child: Icon(
              Icons.chevron_right,
              size: 16,
              color: Colors.grey[400],
            ),
          ),
        );
      }
    }

    return widgets;
  }
}
