import 'package:flutter/material.dart';
import '../../../config/theme/app_colors.dart';

// ============================================
// CATEGORY CHIPS
// ============================================

class CategoryChips extends StatelessWidget {
  final String selected;
  final Function(String) onSelected;

  const CategoryChips({
    super.key,
    required this.selected,
    required this.onSelected,
  });

  static const categories = [
    {'label': 'All', 'icon': Icons.apps},
    {'label': 'Doctors', 'icon': Icons.medical_services},
    {'label': 'Labs', 'icon': Icons.science},
    {'label': 'Pharmacy', 'icon': Icons.local_pharmacy},
    {'label': 'Hospitals', 'icon': Icons.local_hospital},
    {'label': 'Clinics', 'icon': Icons.health_and_safety},
  ];

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      height: 44,
      child: ListView.separated(
        padding: const EdgeInsets.symmetric(horizontal: 16),
        scrollDirection: Axis.horizontal,
        itemCount: categories.length,
        separatorBuilder: (_, __) => const SizedBox(width: 8),
        itemBuilder: (context, index) {
          final category = categories[index];
          final isSelected = selected == category['label'];
          
          return FilterChip(
            selected: isSelected,
            label: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Icon(
                  category['icon'] as IconData,
                  size: 16,
                  color: isSelected ? Colors.white : AppColors.textMuted,
                ),
                const SizedBox(width: 6),
                Text(category['label'] as String),
              ],
            ),
            labelStyle: TextStyle(
              color: isSelected ? Colors.white : AppColors.textBody,
              fontWeight: isSelected ? FontWeight.w600 : FontWeight.w500,
            ),
            backgroundColor: Colors.white,
            selectedColor: AppColors.primaryBlue,
            side: BorderSide(
              color: isSelected ? AppColors.primaryBlue : AppColors.borderLight,
            ),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(20),
            ),
            onSelected: (_) => onSelected(category['label'] as String),
          );
        },
      ),
    );
  }
}

// ============================================
// QUICK ACTIONS (Guest)
// ============================================

class QuickActions extends StatelessWidget {
  final VoidCallback onScanPressed;
  final VoidCallback onBookPressed;
  final VoidCallback onLoginPressed;

  const QuickActions({
    super.key,
    required this.onScanPressed,
    required this.onBookPressed,
    required this.onLoginPressed,
  });

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        gradient: LinearGradient(
          begin: Alignment.topLeft,
          end: Alignment.bottomRight,
          colors: [
            AppColors.primaryBlue.withOpacity(0.1),
            AppColors.aiPurple.withOpacity(0.1),
          ],
        ),
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: AppColors.primaryBlue.withOpacity(0.2)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                decoration: BoxDecoration(
                  color: AppColors.primaryBlue,
                  borderRadius: BorderRadius.circular(12),
                ),
                child: const Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(Icons.auto_awesome, color: Colors.white, size: 14),
                    SizedBox(width: 4),
                    Text(
                      'AI-Powered',
                      style: TextStyle(
                        color: Colors.white,
                        fontSize: 12,
                        fontWeight: FontWeight.w600,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Row(
            children: [
              Expanded(
                child: _QuickActionButton(
                  icon: Icons.qr_code_scanner,
                  label: 'Scan Rx',
                  sublabel: 'Read prescription',
                  color: AppColors.primaryBlue,
                  onTap: onScanPressed,
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: _QuickActionButton(
                  icon: Icons.calendar_today,
                  label: 'Book',
                  sublabel: 'Appointment',
                  color: AppColors.aiPurple,
                  onTap: onBookPressed,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _QuickActionButton extends StatelessWidget {
  final IconData icon;
  final String label;
  final String sublabel;
  final Color color;
  final VoidCallback onTap;

  const _QuickActionButton({
    required this.icon,
    required this.label,
    required this.sublabel,
    required this.color,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.all(16),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(12),
          boxShadow: [
            BoxShadow(
              color: color.withOpacity(0.1),
              blurRadius: 8,
              offset: const Offset(0, 2),
            ),
          ],
        ),
        child: Row(
          children: [
            Container(
              width: 40,
              height: 40,
              decoration: BoxDecoration(
                color: color.withOpacity(0.1),
                borderRadius: BorderRadius.circular(10),
              ),
              child: Icon(icon, color: color, size: 22),
            ),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    label,
                    style: const TextStyle(
                      fontWeight: FontWeight.w600,
                      fontSize: 14,
                    ),
                  ),
                  Text(
                    sublabel,
                    style: TextStyle(
                      color: AppColors.textMuted,
                      fontSize: 11,
                    ),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}

// ============================================
// NEARBY PROVIDERS LIST
// ============================================

class NearbyProvidersList extends StatelessWidget {
  final String category;
  final Function(NearbyProvider) onProviderTap;
  final Function(NearbyProvider) onBookAppointment;

  const NearbyProvidersList({
    super.key,
    required this.category,
    required this.onProviderTap,
    required this.onBookAppointment,
  });

  @override
  Widget build(BuildContext context) {
    // Mock data - replace with actual API call
    final providers = _getMockProviders(category);

    return SliverList(
      delegate: SliverChildBuilderDelegate(
        (context, index) {
          final provider = providers[index];
          return Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 6),
            child: ProviderCard(
              provider: provider,
              onTap: () => onProviderTap(provider),
              onActionTap: () => onBookAppointment(provider),
            ),
          );
        },
        childCount: providers.length,
      ),
    );
  }

  List<NearbyProvider> _getMockProviders(String category) {
    final allProviders = [
      NearbyProvider(
        id: '1',
        name: 'Apollo Clinic',
        type: 'Clinic',
        specialty: 'General Medicine, Pediatrics',
        rating: 4.5,
        reviewCount: 120,
        distance: 2.3,
        address: 'MG Road, Kochi',
        isOpen: true,
        imageUrl: null,
        actionLabel: 'Book Appointment',
      ),
      NearbyProvider(
        id: '2',
        name: 'Dr. Arun Sharma',
        type: 'Doctor',
        specialty: 'Cardiologist',
        rating: 4.8,
        reviewCount: 85,
        distance: 1.5,
        address: 'Heart Care Center, Kochi',
        isOpen: true,
        imageUrl: null,
        actionLabel: 'Book Appointment',
      ),
      NearbyProvider(
        id: '3',
        name: 'Lal Path Labs',
        type: 'Lab',
        specialty: 'Blood Tests, Full Body Checkup',
        rating: 4.2,
        reviewCount: 200,
        distance: 1.1,
        address: 'Panampilly Nagar',
        isOpen: true,
        imageUrl: null,
        actionLabel: 'Book Test',
      ),
      NearbyProvider(
        id: '4',
        name: 'MedPlus Pharmacy',
        type: 'Pharmacy',
        specialty: 'Open 24 hours',
        rating: 4.0,
        reviewCount: 350,
        distance: 0.5,
        address: 'Near Metro Station',
        isOpen: true,
        imageUrl: null,
        actionLabel: 'Get Directions',
      ),
      NearbyProvider(
        id: '5',
        name: 'Aster MIMS Hospital',
        type: 'Hospital',
        specialty: 'Multi-specialty',
        rating: 4.6,
        reviewCount: 500,
        distance: 3.2,
        address: 'Kochi',
        isOpen: true,
        imageUrl: null,
        actionLabel: 'View Details',
      ),
      NearbyProvider(
        id: '6',
        name: 'Dr. Priya Menon',
        type: 'Doctor',
        specialty: 'Dermatologist',
        rating: 4.7,
        reviewCount: 92,
        distance: 2.0,
        address: 'Skin Care Clinic, Edappally',
        isOpen: false,
        imageUrl: null,
        actionLabel: 'Book Appointment',
      ),
    ];

    if (category == 'All') {
      return allProviders;
    }

    final categoryMap = {
      'Doctors': 'Doctor',
      'Labs': 'Lab',
      'Pharmacy': 'Pharmacy',
      'Hospitals': 'Hospital',
      'Clinics': 'Clinic',
    };

    final filterType = categoryMap[category];
    return allProviders.where((p) => p.type == filterType).toList();
  }
}

// ============================================
// PROVIDER CARD
// ============================================

class ProviderCard extends StatelessWidget {
  final NearbyProvider provider;
  final VoidCallback onTap;
  final VoidCallback onActionTap;

  const ProviderCard({
    super.key,
    required this.provider,
    required this.onTap,
    required this.onActionTap,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onTap,
      child: Container(
        padding: const EdgeInsets.all(16),
        decoration: BoxDecoration(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16),
          border: Border.all(color: AppColors.borderLight),
          boxShadow: [
            BoxShadow(
              color: Colors.black.withOpacity(0.03),
              blurRadius: 8,
              offset: const Offset(0, 2),
            ),
          ],
        ),
        child: Column(
          children: [
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Icon/Image
                Container(
                  width: 56,
                  height: 56,
                  decoration: BoxDecoration(
                    color: _getTypeColor(provider.type).withOpacity(0.1),
                    borderRadius: BorderRadius.circular(14),
                  ),
                  child: Icon(
                    _getTypeIcon(provider.type),
                    color: _getTypeColor(provider.type),
                    size: 28,
                  ),
                ),
                const SizedBox(width: 12),
                
                // Info
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          Expanded(
                            child: Text(
                              provider.name,
                              style: const TextStyle(
                                fontWeight: FontWeight.w600,
                                fontSize: 16,
                              ),
                              maxLines: 1,
                              overflow: TextOverflow.ellipsis,
                            ),
                          ),
                          Text(
                            '${provider.distance} km',
                            style: TextStyle(
                              color: AppColors.textMuted,
                              fontSize: 13,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 4),
                      Text(
                        provider.specialty,
                        style: TextStyle(
                          color: AppColors.textMuted,
                          fontSize: 13,
                        ),
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                      ),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          // Rating
                          Icon(
                            Icons.star,
                            color: Colors.amber[600],
                            size: 16,
                          ),
                          const SizedBox(width: 4),
                          Text(
                            '${provider.rating}',
                            style: const TextStyle(
                              fontWeight: FontWeight.w600,
                              fontSize: 13,
                            ),
                          ),
                          Text(
                            ' (${provider.reviewCount})',
                            style: TextStyle(
                              color: AppColors.textMuted,
                              fontSize: 12,
                            ),
                          ),
                          const Spacer(),
                          // Open status
                          Container(
                            padding: const EdgeInsets.symmetric(
                              horizontal: 8,
                              vertical: 4,
                            ),
                            decoration: BoxDecoration(
                              color: provider.isOpen
                                  ? AppColors.success.withOpacity(0.1)
                                  : AppColors.error.withOpacity(0.1),
                              borderRadius: BorderRadius.circular(12),
                            ),
                            child: Text(
                              provider.isOpen ? 'Open' : 'Closed',
                              style: TextStyle(
                                color: provider.isOpen
                                    ? AppColors.success
                                    : AppColors.error,
                                fontSize: 11,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 12),
            // Action Button
            SizedBox(
              width: double.infinity,
              child: OutlinedButton(
                onPressed: onActionTap,
                style: OutlinedButton.styleFrom(
                  foregroundColor: _getTypeColor(provider.type),
                  side: BorderSide(color: _getTypeColor(provider.type)),
                  shape: RoundedRectangleBorder(
                    borderRadius: BorderRadius.circular(10),
                  ),
                ),
                child: Text(provider.actionLabel),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Color _getTypeColor(String type) {
    switch (type) {
      case 'Doctor':
        return AppColors.doctorColor;
      case 'Lab':
        return AppColors.labColor;
      case 'Pharmacy':
        return AppColors.pharmacyColor;
      case 'Hospital':
        return AppColors.hospitalColor;
      case 'Clinic':
        return AppColors.primaryBlue;
      default:
        return AppColors.primaryBlue;
    }
  }

  IconData _getTypeIcon(String type) {
    switch (type) {
      case 'Doctor':
        return Icons.medical_services;
      case 'Lab':
        return Icons.science;
      case 'Pharmacy':
        return Icons.local_pharmacy;
      case 'Hospital':
        return Icons.local_hospital;
      case 'Clinic':
        return Icons.health_and_safety;
      default:
        return Icons.location_on;
    }
  }
}

// ============================================
// MODEL
// ============================================

class NearbyProvider {
  final String id;
  final String name;
  final String type;
  final String specialty;
  final double rating;
  final int reviewCount;
  final double distance;
  final String address;
  final bool isOpen;
  final String? imageUrl;
  final String actionLabel;

  NearbyProvider({
    required this.id,
    required this.name,
    required this.type,
    required this.specialty,
    required this.rating,
    required this.reviewCount,
    required this.distance,
    required this.address,
    required this.isOpen,
    this.imageUrl,
    required this.actionLabel,
  });
}
