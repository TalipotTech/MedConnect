import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../data/models/lab_result_models.dart';
import '../../data/models/patient_lookup_models.dart';
import '../../data/repositories/lab_result_repository.dart';
import 'lab_result_detail_screen.dart';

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
  /// Lab module results, and lab reports added through New Consultation.
  late Future<(List<LabResultSummary>, List<PatientLabResultItem>)> _labResultsFuture;

  @override
  void initState() {
    super.initState();
    _loadLabResults();
  }

  void _loadLabResults() {
    final repository = ref.read(labResultRepositoryProvider);
    setState(() {
      _labResultsFuture = () async {
        final results = await Future.wait([
          // The older lab module list; an error there shouldn't hide the reports.
          repository.getPatientLabResults(widget.patientId).catchError((_) => <LabResultSummary>[]),
          repository.getConsultationLabReports(widget.patientId),
        ]);
        return (results[0] as List<LabResultSummary>, results[1] as List<PatientLabResultItem>);
      }();
    });
  }

  Future<void> _addLabReport() async {
    // Read like a New Consultation, so the report is also used by the AI analyses.
    await context.push('/consultation/capture/${widget.patientId}');
    if (mounted) _loadLabResults();
  }

  Widget _buildReportCard(PatientLabResultItem report) {
    final d = report.testDate;
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: ListTile(
        leading: const Icon(Icons.biotech, color: Colors.deepPurple),
        title: Text(report.resultType),
        subtitle: Text([
          if (report.labName != null) report.labName!,
          '${d.day}/${d.month}/${d.year}',
        ].join(' · ')),
        trailing: const Icon(Icons.chevron_right),
        onTap: () async {
          await context.push('/consultation/details/${report.consultationId ?? report.id}');
          if (mounted) _loadLabResults();
        },
      ),
    );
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
        child: FutureBuilder<(List<LabResultSummary>, List<PatientLabResultItem>)>(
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

            final labResults = snapshot.data?.$1 ?? const <LabResultSummary>[];
            final reports = snapshot.data?.$2 ?? const <PatientLabResultItem>[];

            if (labResults.isEmpty && reports.isEmpty) {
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
                      'Tap Add lab report to photograph one. It is also used in the AI analysis.',
                      style: Theme.of(context).textTheme.bodySmall,
                      textAlign: TextAlign.center,
                    ),
                  ],
                ),
              );
            }

            return ListView.builder(
              padding: const EdgeInsets.all(16),
              itemCount: reports.length + labResults.length,
              itemBuilder: (context, index) {
                if (index < reports.length) return _buildReportCard(reports[index]);
                final labResult = labResults[index - reports.length];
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
        onPressed: _addLabReport,
        icon: const Icon(Icons.camera_alt),
        label: const Text('Add lab report'),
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
