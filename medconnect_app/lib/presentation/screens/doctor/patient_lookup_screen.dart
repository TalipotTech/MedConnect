import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../../core/providers/patient_provider.dart';
import '../../../data/models/patient_lookup_models.dart';
import '../../../data/models/patient_model.dart';
import '../../widgets/scan_quality.dart';
import '../../widgets/patient_health_state_card.dart';

/// Arguments for /patient/create when opened from the patient dashboard: the phone searched
/// and the demographics read from scans, so the doctor doesn't retype them.
class CreatePatientArgs {
  final String phone;
  final PatientSuggestion? suggestion;

  /// When set, the form edits this registered patient instead of creating one.
  final PatientModel? existing;

  const CreatePatientArgs({required this.phone, this.suggestion, this.existing});
}

/// True for names that mean "not recorded" ("Unknown", blank…).
bool isPlaceholderName(String? name) {
  final n = name?.trim().toLowerCase() ?? '';
  return n.isEmpty || n == 'unknown' || n == 'n/a' || n == 'na' || n == 'patient';
}

/// Doctor's patient dashboard: search by phone, then see the registered patient (with patient
/// ID), latest vitals, prescriptions scanned at any facility, lab results and consultations.
/// When the phone isn't registered yet, "New consultation" registers the patient (details
/// filled from scans) and opens the consultation.
class PatientLookupScreen extends ConsumerStatefulWidget {
  final String? initialPhone;

  const PatientLookupScreen({super.key, this.initialPhone});

  @override
  ConsumerState<PatientLookupScreen> createState() => _PatientLookupScreenState();
}

class _PatientLookupScreenState extends ConsumerState<PatientLookupScreen> {
  late final TextEditingController _phoneController;
  Future<PatientLookupResult>? _future;

  @override
  void initState() {
    super.initState();
    _phoneController = TextEditingController(text: widget.initialPhone ?? '');
    if (_digits(_phoneController.text).length >= 10) _search();
  }

  @override
  void dispose() {
    _phoneController.dispose();
    super.dispose();
  }

  static String _digits(String value) => value.replaceAll(RegExp(r'\D'), '');

  void _search() {
    final phone = _digits(_phoneController.text);
    if (phone.length < 10) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Enter a 10-digit phone number')),
      );
      return;
    }
    FocusScope.of(context).unfocus();
    setState(() {
      _future = ref.read(patientRepositoryProvider).lookupByPhone(phone);
    });
  }

  bool _registering = false;

  /// Registers the phone (name, gender and date of birth from scans), then opens a consultation.
  Future<void> _registerAndConsult(PatientLookupResult result) async {
    final messenger = ScaffoldMessenger.of(context);
    setState(() => _registering = true);
    try {
      final r = await ref.read(patientRepositoryProvider).findOrRegisterByPhone(result.phone);
      if (!mounted) return;
      ref.invalidate(patientListProvider);
      if (r.created) {
        messenger.showSnackBar(SnackBar(
          content: Text('Registered ${r.patient.fullName ?? 'new patient'} (${r.patient.patientCode ?? r.patient.phone})'),
        ));
      }
      _search(); // the card now shows the registered patient
      await context.push('/consultation/capture/${r.patient.id}');
    } catch (e) {
      if (!mounted) return;
      messenger.showSnackBar(const SnackBar(
        content: Text('Could not register the patient. Check the connection and try again.'),
      ));
    } finally {
      if (mounted) setState(() => _registering = false);
    }
  }

  Future<void> _editPatient(PatientLookupResult result) async {
    final updated = await context.push<PatientModel>(
      '/patient/create',
      extra: CreatePatientArgs(phone: result.phone, suggestion: result.suggested, existing: result.patient),
    );
    if (updated != null && mounted) _search();
  }

  static String _formatDate(DateTime t) => '${t.day}/${t.month}/${t.year}';

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Patient dashboard')),
      body: ListView(
        padding: const EdgeInsets.all(12),
        children: [
          _buildSearchBox(),
          const SizedBox(height: 12),
          if (_future == null)
            Padding(
              padding: const EdgeInsets.all(24),
              child: Text(
                'Enter the patient\'s phone number to see their records from every facility.',
                textAlign: TextAlign.center,
                style: TextStyle(color: Colors.grey[700]),
              ),
            )
          else
            FutureBuilder<PatientLookupResult>(
              future: _future,
              builder: (context, snapshot) {
                if (snapshot.connectionState != ConnectionState.done) {
                  return const Padding(
                    padding: EdgeInsets.all(32),
                    child: Center(child: CircularProgressIndicator()),
                  );
                }
                if (snapshot.hasError) {
                  final error = snapshot.error;
                  final message = error is DioException && error.response?.statusCode == 403
                      ? 'Only doctors can look up patients.'
                      : 'Could not load the patient. Please try again.';
                  return Padding(
                    padding: const EdgeInsets.all(24),
                    child: Text(message, textAlign: TextAlign.center),
                  );
                }
                return _buildResult(snapshot.data!);
              },
            ),
        ],
      ),
    );
  }

  Widget _buildSearchBox() {
    return Row(
      children: [
        Expanded(
          child: TextField(
            controller: _phoneController,
            keyboardType: TextInputType.phone,
            inputFormatters: [FilteringTextInputFormatter.allow(RegExp(r'[0-9+ ]'))],
            textInputAction: TextInputAction.search,
            onSubmitted: (_) => _search(),
            decoration: const InputDecoration(
              labelText: 'Patient phone number',
              prefixIcon: Icon(Icons.phone),
              border: OutlineInputBorder(),
              isDense: true,
            ),
          ),
        ),
        const SizedBox(width: 8),
        FilledButton.icon(
          onPressed: _search,
          icon: const Icon(Icons.search),
          label: const Text('Search'),
        ),
      ],
    );
  }

  Widget _buildResult(PatientLookupResult result) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.stretch,
      children: [
        result.patient != null ? _buildPatientCard(result) : _buildNotRegisteredCard(result),
        if (result.patient != null)
          PatientHealthStateCard(key: ValueKey('health-${result.patient!.id}'), patientId: result.patient!.id),
        if (result.latestVitals != null) _buildVitalsCard(result.latestVitals!),
        _sectionTitle('Prescriptions', result.prescriptions.length, Icons.receipt_long),
        if (result.prescriptions.isEmpty)
          _emptyNote('No prescriptions found for this number.')
        else
          ...result.prescriptions.map(_buildPrescriptionCard),
        _sectionTitle('Lab results', result.labResults.length, Icons.biotech),
        if (result.labResults.isEmpty)
          _emptyNote('No lab results yet. Add a lab report with New consultation and it will show here.')
        else
          ...result.labResults.map((l) => Card(
                child: ListTile(
                  leading: const Icon(Icons.biotech),
                  title: Text(l.resultType),
                  subtitle: Text('${l.labName ?? 'Lab'} · ${_formatDate(l.testDate)}'),
                  trailing: l.consultationId != null ? const Icon(Icons.chevron_right) : null,
                  onTap: l.consultationId != null
                      ? () => context.push('/consultation/details/${l.consultationId}')
                      : null,
                ),
              )),
        _sectionTitle('Consultations', result.consultations.length, Icons.medical_services),
        if (result.consultations.isEmpty)
          _emptyNote('No consultations yet.')
        else
          ...result.consultations.map((c) => Card(
                child: ListTile(
                  leading: const Icon(Icons.medical_services),
                  title: Text(c.documentTitle ?? c.doctorName ?? 'Consultation'),
                  subtitle: Text([
                    if (c.facilityName != null) c.facilityName!,
                    c.documentDate ?? _formatDate(c.createdAt),
                    if (c.summaryTags != null) c.summaryTags!,
                  ].join(' · ')),
                  trailing: const Icon(Icons.chevron_right),
                  onTap: () => context.push('/consultation/details/${c.id}'),
                ),
              )),
        const SizedBox(height: 24),
      ],
    );
  }

  Widget _buildPatientCard(PatientLookupResult result) {
    final patient = result.patient!;
    final s = result.suggested;
    final missing = isPlaceholderName(patient.fullName) || patient.gender == null || patient.dateOfBirth == null;
    final canFillFromScans = missing && s != null;
    final details = [
      if (patient.age != null) '${patient.age} years',
      if (patient.gender != null) patient.gender!,
      if (patient.bloodGroup != null) 'Blood group ${patient.bloodGroup}',
    ];
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                CircleAvatar(
                  backgroundColor: Theme.of(context).colorScheme.primary,
                  child: const Icon(Icons.person, color: Colors.white),
                ),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(isPlaceholderName(patient.fullName) ? 'Name not recorded' : patient.fullName!,
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.bold)),
                      Text(patient.phone, style: TextStyle(color: Colors.grey[700])),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 8),
            Wrap(
              spacing: 6,
              runSpacing: 4,
              children: [
                ScanInfoChip('Patient ID: ${patient.patientCode ?? patient.id}',
                    icon: Icons.badge, color: Colors.indigo),
                for (final d in details) ScanInfoChip(d, icon: Icons.info_outline),
              ],
            ),
            if (canFillFromScans) ...[
              const SizedBox(height: 8),
              Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: Colors.blue.shade50,
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Text(
                  'Some details are missing. Scans show: ${[
                    s.fullName,
                    if (s.age != null) '${s.age} years',
                    s.gender,
                  ].whereType<String>().join(', ')}',
                  style: const TextStyle(fontSize: 13),
                ),
              ),
            ],
            const SizedBox(height: 8),
            Wrap(
              spacing: 8,
              runSpacing: 4,
              children: [
                if (canFillFromScans)
                  FilledButton.icon(
                    onPressed: () => _editPatient(result),
                    icon: const Icon(Icons.auto_fix_high, size: 18),
                    label: const Text('Update from scans'),
                  )
                else
                  OutlinedButton.icon(
                    onPressed: () => _editPatient(result),
                    icon: const Icon(Icons.edit, size: 18),
                    label: const Text('Edit details'),
                  ),
                FilledButton.icon(
                  onPressed: () => context.push('/consultation/capture/${patient.id}'),
                  icon: const Icon(Icons.camera_alt, size: 18),
                  label: const Text('New consultation'),
                ),
                OutlinedButton.icon(
                  onPressed: () => context.push('/doctor-prescription-scan/${patient.id}'),
                  icon: const Icon(Icons.document_scanner, size: 18),
                  label: const Text('Scan prescription'),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildNotRegisteredCard(PatientLookupResult result) {
    final s = result.suggested;
    return Card(
      color: Colors.blue.shade50,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(Icons.person_add_alt_1, color: Colors.blue.shade800),
                const SizedBox(width: 8),
                Expanded(
                  child: Text('Not registered yet',
                      style: TextStyle(fontWeight: FontWeight.bold, color: Colors.blue.shade900)),
                ),
              ],
            ),
            const SizedBox(height: 6),
            if (s != null) ...[
              Text('Found on scans: ${[
                s.fullName,
                if (s.age != null) '${s.age} years',
                s.gender,
              ].whereType<String>().join(', ')}'),
              if (s.source != null)
                Text('From ${s.source}', style: TextStyle(fontSize: 12, color: Colors.grey[700])),
              const SizedBox(height: 4),
              Text('These details are saved when you start the consultation. You can edit them later.',
                  style: TextStyle(fontSize: 12, color: Colors.grey[700])),
            ] else
              Text(result.hasAnyData
                  ? 'No name could be read from the scans for this number.'
                  : 'Nothing is on record for this number yet.'),
            const SizedBox(height: 8),
            FilledButton.icon(
              onPressed: _registering ? null : () => _registerAndConsult(result),
              icon: _registering
                  ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2))
                  : const Icon(Icons.camera_alt, size: 18),
              label: const Text('New consultation'),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildVitalsCard(PatientLatestVitals latest) {
    final entries = latest.vitals.entries;
    if (entries.isEmpty) return const SizedBox.shrink();
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                const Icon(Icons.monitor_heart, color: Colors.red),
                const SizedBox(width: 8),
                const Expanded(child: Text('Latest vitals', style: TextStyle(fontWeight: FontWeight.bold))),
                Text(latest.visitDate ?? _formatDate(latest.scannedAt),
                    style: TextStyle(fontSize: 12, color: Colors.grey[700])),
              ],
            ),
            const SizedBox(height: 6),
            Wrap(
              spacing: 12,
              runSpacing: 4,
              children: [
                for (final e in entries)
                  Text('${e.key}: ${e.value}', style: const TextStyle(fontWeight: FontWeight.w600)),
              ],
            ),
            if (latest.sourceName != null)
              Text('From ${latest.sourceName}', style: TextStyle(fontSize: 12, color: Colors.grey[700])),
          ],
        ),
      ),
    );
  }

  Widget _buildPrescriptionCard(PatientHistoryItem item) {
    final subtitle = [
      if (item.doctorName != null) item.doctorName!,
      if (item.clinicName != null) item.clinicName!,
    ].join(' · ');
    return Card(
      child: InkWell(
        onTap: () => context.push(item.route),
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Icon(
                    item.kind == 'doctor'
                        ? Icons.medical_services
                        : item.kind == 'self'
                            ? Icons.person
                            : Icons.local_pharmacy,
                    size: 18,
                    color: Theme.of(context).colorScheme.primary,
                  ),
                  const SizedBox(width: 6),
                  Expanded(
                    child: Text(item.sourceName,
                        style: const TextStyle(fontWeight: FontWeight.bold), overflow: TextOverflow.ellipsis),
                  ),
                  Text('Visit ${item.visitDate ?? '-'}', style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                ],
              ),
              if (subtitle.isNotEmpty) ...[
                const SizedBox(height: 4),
                Text(subtitle),
              ],
              if (item.diagnosis.isNotEmpty) ...[
                const SizedBox(height: 2),
                Text('Diagnosis: ${item.diagnosis.join(', ')}', style: TextStyle(color: Colors.grey[800])),
              ],
              const SizedBox(height: 6),
              Wrap(
                spacing: 6,
                runSpacing: 4,
                children: [
                  ScanQualityBadge(item.ocrQuality),
                  ScanInfoChip('${item.medicineCount} medicines', icon: Icons.medication),
                  if (item.hasVitals)
                    const ScanInfoChip('Vitals', icon: Icons.monitor_heart, color: Colors.red),
                  ScanInfoChip('Scanned ${_formatDate(item.scannedAt)}', icon: Icons.schedule),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _sectionTitle(String title, int count, IconData icon) {
    return Padding(
      padding: const EdgeInsets.only(top: 16, bottom: 6),
      child: Row(
        children: [
          Icon(icon, size: 20),
          const SizedBox(width: 6),
          Text('$title ($count)', style: Theme.of(context).textTheme.titleMedium),
        ],
      ),
    );
  }

  Widget _emptyNote(String text) => Padding(
        padding: const EdgeInsets.symmetric(vertical: 4),
        child: Text(text, style: TextStyle(color: Colors.grey[700])),
      );
}
