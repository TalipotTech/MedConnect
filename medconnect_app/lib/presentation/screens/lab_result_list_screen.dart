import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/lab_result_models.dart';
import '../../data/repositories/lab_result_repository.dart';
import 'lab_result_detail_screen.dart';
import 'lab_result_scan_screen.dart';

class LabResultListScreen extends ConsumerStatefulWidget {
  final int patientId;
  final String patientName;

  const LabResultListScreen({
    super.key,
    required this.patientId,
    required this.patientName,
  });

  @override
  ConsumerState<LabResultListScreen> createState() => _LabResultListScreenState();
}

class _LabResultListScreenState extends ConsumerState<LabResultListScreen> {
  late Future<List<LabResultSummary>> _labResultsFuture;

  @override
  void initState() {
    super.initState();
    _loadLabResults();
  }

  void _loadLabResults() {
    final repository = ref.read(labResultRepositoryProvider);
    setState(() {
      _labResultsFuture = repository.getPatientLabResults(widget.patientId);
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text('Lab Results - ${widget.patientName}'),
        elevation: 0,
      ),
      body: RefreshIndicator(
        onRefresh: () async {
          _loadLabResults();
        },
        child: FutureBuilder<List<LabResultSummary>>(
          future: _labResultsFuture,
          builder: (context, snapshot) {
            if (snapshot.connectionState == ConnectionState.waiting) {
              return const Center(child: CircularProgressIndicator());
            }

            if (snapshot.hasError) {
              return Center(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Icon(Icons.error_outline, size: 64, color: Colors.red[300]),
                    const SizedBox(height: 16),
                    Text(
                      'Error loading lab results',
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
                      onPressed: _loadLabResults,
                      child: const Text('Retry'),
                    ),
                  ],
                ),
              );
            }

            final labResults = snapshot.data ?? [];

            if (labResults.isEmpty) {
              return Center(
                child: Column(
                  mainAxisAlignment: MainAxisAlignment.center,
                  children: [
                    Icon(Icons.biotech_outlined, size: 64, color: Colors.grey[400]),
                    const SizedBox(height: 16),
                    Text(
                      'No lab results found',
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                    const SizedBox(height: 8),
                    Text(
                      'Upload a lab result to get started',
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                  ],
                ),
              );
            }

            return ListView.builder(
              padding: const EdgeInsets.all(16),
              itemCount: labResults.length,
              itemBuilder: (context, index) {
                final labResult = labResults[index];
                return _LabResultCard(
                  labResult: labResult,
                  onTap: () async {
                    final result = await Navigator.push(
                      context,
                      MaterialPageRoute(
                        builder: (context) => LabResultDetailScreen(
                          labResultId: labResult.id,
                        ),
                      ),
                    );
                    if (result == true) {
                      _loadLabResults();
                    }
                  },
                );
              },
            );
          },
        ),
      ),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () async {
          final result = await Navigator.push(
            context,
            MaterialPageRoute(
              builder: (context) => LabResultScanScreen(
                patientId: widget.patientId,
              ),
            ),
          );
          if (result == true) {
            _loadLabResults();
          }
        },
        icon: const Icon(Icons.camera_alt),
        label: const Text('Upload Lab Result'),
      ),
    );
  }
}

class _LabResultCard extends StatelessWidget {
  final LabResultSummary labResult;
  final VoidCallback onTap;

  const _LabResultCard({
    required this.labResult,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Expanded(
                    child: Text(
                      labResult.resultType,
                      style: Theme.of(context).textTheme.titleMedium,
                    ),
                  ),
                  if (labResult.abnormalCount != null && labResult.abnormalCount! > 0)
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                      decoration: BoxDecoration(
                        color: Colors.red[50],
                        borderRadius: BorderRadius.circular(12),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.warning, size: 16, color: Colors.red[700]),
                          const SizedBox(width: 4),
                          Text(
                            '${labResult.abnormalCount} Abnormal',
                            style: TextStyle(
                              color: Colors.red[700],
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                        ],
                      ),
                    ),
                ],
              ),
              const SizedBox(height: 12),
              if (labResult.labName != null) ...[
                Row(
                  children: [
                    const Icon(Icons.local_hospital, size: 20, color: Colors.grey),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        labResult.labName!,
                        style: Theme.of(context).textTheme.bodyMedium,
                      ),
                    ),
                  ],
                ),
                const SizedBox(height: 8),
              ],
              Row(
                children: [
                  const Icon(Icons.science, size: 20, color: Colors.grey),
                  const SizedBox(width: 8),
                  Text(
                    '${labResult.testCount ?? 0} test${(labResult.testCount ?? 0) != 1 ? 's' : ''}',
                    style: Theme.of(context).textTheme.bodyMedium,
                  ),
                  const Spacer(),
                  if (labResult.testDate != null)
                    Text(
                      _formatDate(labResult.testDate!),
                      style: Theme.of(context).textTheme.bodySmall,
                    ),
                ],
              ),
            ],
          ),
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
