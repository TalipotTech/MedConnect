import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../core/constants/api_constants.dart';
import '../../data/models/lab_result_models.dart';
import '../../data/repositories/lab_result_repository.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';

class LabResultDetailScreen extends ConsumerStatefulWidget {
  final int labResultId;

  const LabResultDetailScreen({super.key, required this.labResultId});

  @override
  ConsumerState<LabResultDetailScreen> createState() =>
      _LabResultDetailScreenState();
}

class _LabResultDetailScreenState
    extends ConsumerState<LabResultDetailScreen> {
  late Future<LabResultDetailResponse> _labResultFuture;

  @override
  void initState() {
    super.initState();
    _loadLabResult();
  }

  void _loadLabResult() {
    final repository = ref.read(labResultRepositoryProvider);
    setState(() {
      _labResultFuture = repository.getLabResultById(widget.labResultId);
    });
  }

  @override
  Widget build(BuildContext context) {
    return AppLayout(
      breadcrumbs: [
        const BreadcrumbItem(
          label: 'Dashboard',
          route: '/dashboard',
          icon: Icons.dashboard,
        ),
        const BreadcrumbItem(
          label: 'Lab Results',
          route: '/lab-results',
          icon: Icons.science,
        ),
        BreadcrumbItem(
          label: 'Lab Result #${widget.labResultId}',
          icon: Icons.description,
        ),
      ],
      child: Scaffold(
        appBar: AppBar(
          title: const Text('Lab Result Details'),
          elevation: 0,
        ),
        body: FutureBuilder<LabResultDetailResponse>(
        future: _labResultFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }

          if (snapshot.hasError) {
            return Center(
              child: Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  Icon(Icons.error_outline,
                      size: 64, color: Colors.red[300]),
                  const SizedBox(height: 16),
                  Text(
                    'Error loading lab result',
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  const SizedBox(height: 8),
                  Text(
                    snapshot.error.toString(),
                    style: Theme.of(context).textTheme.bodySmall,
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 16),
                  ElevatedButton(
                    onPressed: _loadLabResult,
                    child: const Text('Retry'),
                  ),
                ],
              ),
            );
          }

          final labResult = snapshot.data!;

          return SingleChildScrollView(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                // Lab Result Image
                if (labResult.imageUrl != null)
                  ClipRRect(
                    borderRadius: BorderRadius.circular(12),
                    child: Image.network(
                      ApiConstants.resolveMediaUrl(labResult.imageUrl!),
                      fit: BoxFit.cover,
                      width: double.infinity,
                      height: 200,
                      loadingBuilder: (context, child, loadingProgress) {
                        if (loadingProgress == null) return child;
                        return Container(
                          height: 200,
                          color: Colors.grey[200],
                          child: Center(
                            child: CircularProgressIndicator(
                              value: loadingProgress.expectedTotalBytes != null
                                  ? loadingProgress.cumulativeBytesLoaded /
                                      loadingProgress.expectedTotalBytes!
                                  : null,
                            ),
                          ),
                        );
                      },
                      errorBuilder: (context, error, stackTrace) {
                        print('Image load error: $error');
                        print('Image URL: ${labResult.imageUrl}');
                        return Container(
                          height: 200,
                          color: Colors.grey[300],
                          child: Center(
                            child: Column(
                              mainAxisAlignment: MainAxisAlignment.center,
                              children: [
                                const Icon(Icons.broken_image, size: 64, color: Colors.grey),
                                const SizedBox(height: 8),
                                Text(
                                  'Failed to load image',
                                  style: Theme.of(context).textTheme.bodySmall,
                                ),
                              ],
                            ),
                          ),
                        );
                      },
                    ),
                  ),
                const SizedBox(height: 24),

                // Patient & Lab Info
                if (labResult.patientName != null)
                  _InfoSection(
                    title: 'Patient',
                    value: labResult.patientName!,
                    icon: Icons.person,
                  ),
                if (labResult.labName != null) ...[
                  const SizedBox(height: 12),
                  _InfoSection(
                    title: 'Lab',
                    value: labResult.labName!,
                    icon: Icons.local_hospital,
                  ),
                ],
                if (labResult.patientName != null) const SizedBox(height: 12),
                if (labResult.resultType != null)
                  _InfoSection(
                    title: 'Test Type',
                    value: labResult.resultType!,
                    icon: Icons.science,
                  ),
                if (labResult.testDate != null) ...[
                  const SizedBox(height: 12),
                  _InfoSection(
                    title: 'Test Date',
                    value: _formatDate(labResult.testDate!),
                    icon: Icons.calendar_today,
                  ),
                ],
                const SizedBox(height: 24),

                // Test Parameters
                if (labResult.extractedData != null) ...[
                  Text(
                    'Test Results (${labResult.extractedData!.parameters.length})',
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                  const SizedBox(height: 12),
                  ...labResult.extractedData!.parameters.map((parameter) {
                    return _TestParameterCard(parameter: parameter);
                  }),
                ] else
                  Center(
                    child: Padding(
                      padding: const EdgeInsets.all(32.0),
                      child: Column(
                        children: [
                          Icon(Icons.info_outline, size: 64, color: Colors.grey[400]),
                          const SizedBox(height: 16),
                          Text(
                            'No test parameters available',
                            style: Theme.of(context).textTheme.titleMedium,
                          ),
                        ],
                      ),
                    ),
                  ),
              ],
            ),
          );
        },
        ),
      ),
    );
  }

  String _formatDate(String dateStr) {
    try {
      final date = DateTime.parse(dateStr);
      return '${date.day}/${date.month}/${date.year}';
    } catch (e) {
      return dateStr;
    }
  }
}

class _InfoSection extends StatelessWidget {
  final String title;
  final String value;
  final IconData icon;

  const _InfoSection({
    required this.title,
    required this.value,
    required this.icon,
  });

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, size: 20, color: Colors.grey),
        const SizedBox(width: 8),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Text(
                title,
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Colors.grey,
                    ),
              ),
              Text(
                value,
                style: Theme.of(context).textTheme.bodyLarge,
              ),
            ],
          ),
        ),
      ],
    );
  }
}

class _TestParameterCard extends StatelessWidget {
  final TestParameter parameter;

  const _TestParameterCard({required this.parameter});

  @override
  Widget build(BuildContext context) {
    final isAbnormal = parameter.isAbnormal;

    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      color: isAbnormal ? Colors.red[50] : null,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    parameter.testName ?? 'Unknown Test',
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                ),
                if (isAbnormal)
                  Container(
                    padding:
                        const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: Colors.red[100],
                      borderRadius: BorderRadius.circular(4),
                    ),
                    child: Row(
                      children: [
                        Icon(Icons.warning, size: 16, color: Colors.red[900]),
                        const SizedBox(width: 4),
                        Text(
                          parameter.flag ?? 'Abnormal',
                          style: TextStyle(
                            color: Colors.red[900],
                            fontSize: 12,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
              ],
            ),
            const SizedBox(height: 8),
            Row(
              children: [
                Text(
                  'Value: ',
                  style: Theme.of(context).textTheme.bodySmall?.copyWith(
                        color: Colors.grey,
                      ),
                ),
                Text(
                  '${parameter.value ?? 'N/A'} ${parameter.unit ?? ''}',
                  style: Theme.of(context).textTheme.bodyLarge?.copyWith(
                        fontWeight: FontWeight.bold,
                      ),
                ),
              ],
            ),
            if (parameter.referenceRange != null &&
                parameter.referenceRange!.isNotEmpty) ...[
              const SizedBox(height: 4),
              Text(
                'Reference Range: ${parameter.referenceRange}',
                style: Theme.of(context).textTheme.bodySmall?.copyWith(
                      color: Colors.grey,
                    ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
