import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/providers/patient_provider.dart';
import '../../data/models/patient_model.dart';
import '../widgets/app_layout.dart';
import '../widgets/breadcrumbs.dart';
import '../../data/repositories/patient_repository.dart';
import 'doctor/patient_lookup_screen.dart';

class CreatePatientScreen extends ConsumerStatefulWidget {
  /// Phone and scan-read demographics to pre-fill (from the patient dashboard), if any.
  final CreatePatientArgs? args;

  const CreatePatientScreen({super.key, this.args});

  @override
  ConsumerState<CreatePatientScreen> createState() => _CreatePatientScreenState();
}

class _CreatePatientScreenState extends ConsumerState<CreatePatientScreen> {
  final _formKey = GlobalKey<FormState>();
  final _phoneController = TextEditingController();
  final _nameController = TextEditingController();
  final _dobController = TextEditingController();
  final _emergencyContactController = TextEditingController();
  
  String? _selectedGender;
  String? _selectedBloodGroup;
  DateTime? _selectedDate;
  bool _isLoading = false;

  final List<String> _genders = ['Male', 'Female', 'Other'];
  final List<String> _bloodGroups = ['A+', 'A-', 'B+', 'B-', 'AB+', 'AB-', 'O+', 'O-'];

  /// Set when the date of birth was estimated from the age on a scan.
  String? _dobHint;
  String? _prefillSource;

  @override
  void initState() {
    super.initState();
    final args = widget.args;
    if (args == null) return;
    final existing = args.existing;
    final s = args.suggestion;
    _phoneController.text = existing?.phone ?? args.phone;

    // Registered details win; scan-read details fill the gaps.
    var usedScan = false;
    if (existing != null && !isPlaceholderName(existing.fullName)) {
      _nameController.text = existing.fullName!;
    } else if (s?.fullName != null) {
      _nameController.text = s!.fullName!;
      usedScan = true;
    }
    if (_genders.contains(existing?.gender)) {
      _selectedGender = existing!.gender;
    } else if (_genders.contains(s?.gender)) {
      _selectedGender = s!.gender;
      usedScan = true;
    }
    final existingDob = DateTime.tryParse(existing?.dateOfBirth ?? '');
    final scanDob = DateTime.tryParse(s?.estimatedDateOfBirth ?? '');
    if (existingDob != null) {
      _selectedDate = existingDob;
      _dobController.text = existing!.dateOfBirth!;
    } else if (scanDob != null) {
      _selectedDate = scanDob;
      _dobController.text = s!.estimatedDateOfBirth!;
      _dobHint = 'Estimated from age ${s.age} on ${s.ageOnDate ?? 'the scan'}. Please check.';
      usedScan = true;
    }
    if (_bloodGroups.contains(existing?.bloodGroup)) _selectedBloodGroup = existing!.bloodGroup;
    _emergencyContactController.text = existing?.emergencyContact ?? '';
    if (usedScan) _prefillSource = s?.source;
  }

  bool get _isEdit => widget.args?.existing != null;

  @override
  void dispose() {
    _phoneController.dispose();
    _nameController.dispose();
    _dobController.dispose();
    _emergencyContactController.dispose();
    super.dispose();
  }

  Future<void> _selectDate() async {
    final DateTime? picked = await showDatePicker(
      context: context,
      initialDate: _selectedDate ?? DateTime.now().subtract(const Duration(days: 365 * 30)),
      firstDate: DateTime(1900),
      lastDate: DateTime.now(),
    );
    
    if (picked != null) {
      setState(() {
        _selectedDate = picked;
        _dobController.text = picked.toIso8601String().split('T')[0];
        _dobHint = null;
      });
    }
  }

  Future<void> _handleSubmit() async {
    if (!_formKey.currentState!.validate()) return;

    setState(() => _isLoading = true);

    final request = PatientCreateRequest(
      phone: _phoneController.text.trim(),
      fullName: _nameController.text.trim().isNotEmpty ? _nameController.text.trim() : null,
      dateOfBirth: _selectedDate != null ? _selectedDate!.toIso8601String().split('T')[0] : null,
      gender: _selectedGender,
      bloodGroup: _selectedBloodGroup,
      emergencyContact: _emergencyContactController.text.trim().isNotEmpty
          ? _emergencyContactController.text.trim()
          : null,
    );

    if (_isEdit) {
      await _saveExisting(request);
      return;
    }

    try {
      final patient = await ref.read(patientRepositoryProvider).createPatient(request);
      ref.read(patientListProvider.notifier).loadPatients();
      if (!mounted) return;
      setState(() => _isLoading = false);

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Patient created. Patient ID: ${patient.patientCode ?? patient.id}'),
          backgroundColor: Colors.green,
        ),
      );
      if (context.canPop()) {
        context.pop(patient);
      } else {
        context.go('/doctor/patient-lookup', extra: patient.phone);
      }
    } on PatientAlreadyExistsException catch (e) {
      if (!mounted) return;
      setState(() => _isLoading = false);
      await _showAlreadyRegistered(e.existing);
    } catch (e) {
      if (!mounted) return;
      setState(() => _isLoading = false);
      String message = 'Failed to create patient. Please try again.';
      if (e is DioException) {
        final data = e.response?.data;
        if (data is Map && data['errors'] is Map) {
          message = (data['errors'] as Map).values.expand((v) => v is List ? v : [v]).join('\n');
        } else if (data is Map && data['error'] != null) {
          message = data['error'].toString();
        }
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(message), backgroundColor: Colors.red),
      );
    }
  }

  /// Edit mode: update the registered patient with the form's values.
  Future<void> _saveExisting(PatientCreateRequest request) async {
    final existing = widget.args!.existing!;
    try {
      final updated = await ref.read(patientRepositoryProvider).updatePatient(existing.id, {
        if (request.fullName != null) 'fullName': request.fullName,
        if (request.dateOfBirth != null) 'dateOfBirth': request.dateOfBirth,
        if (request.gender != null) 'gender': request.gender,
        if (request.bloodGroup != null) 'bloodGroup': request.bloodGroup,
        if (request.emergencyContact != null) 'emergencyContact': request.emergencyContact,
      });
      ref.read(patientListProvider.notifier).loadPatients();
      if (!mounted) return;
      setState(() => _isLoading = false);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('Patient ${updated.patientCode ?? updated.id} saved'),
          backgroundColor: Colors.green,
        ),
      );
      if (context.canPop()) {
        context.pop(updated);
      } else {
        context.go('/doctor/patient-lookup', extra: updated.phone);
      }
    } catch (e) {
      if (!mounted) return;
      setState(() => _isLoading = false);
      String message = 'Failed to save patient. Please try again.';
      if (e is DioException && e.response?.data is Map) {
        final data = e.response!.data as Map;
        if (data['errors'] is Map) {
          message = (data['errors'] as Map).values.expand((v) => v is List ? v : [v]).join('\n');
        } else if (data['error'] != null) {
          message = data['error'].toString();
        }
      }
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(message), backgroundColor: Colors.red),
      );
    }
  }

  Future<void> _showAlreadyRegistered(PatientModel? existing) async {
    final open = await showDialog<bool>(
      context: context,
      builder: (dialogContext) => AlertDialog(
        title: const Text('Already registered'),
        content: Text(existing == null
            ? 'A patient with this phone number is already registered.'
            : '${existing.fullName ?? 'A patient'} is already registered with this phone number '
                '(Patient ID: ${existing.patientCode ?? existing.id}).'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(dialogContext, false),
            child: const Text('Cancel'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(dialogContext, true),
            child: const Text('Open patient'),
          ),
        ],
      ),
    );
    if (open == true && mounted) {
      final phone = existing?.phone ?? _phoneController.text.trim();
      if (widget.args != null && context.canPop()) {
        // Opened from the patient dashboard: go back to it (it reloads).
        context.pop(existing);
      } else if (context.canPop()) {
        // Opened elsewhere (dashboard, patient list): show this patient's dashboard instead of the form.
        context.pushReplacement('/doctor/patient-lookup', extra: phone);
      } else {
        context.go('/doctor/patient-lookup', extra: phone);
      }
    }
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
        BreadcrumbItem(
          label: _isEdit ? 'Edit Patient' : 'New Patient',
          icon: _isEdit ? Icons.edit : Icons.person_add,
        ),
      ],
      child: SingleChildScrollView(
        padding: const EdgeInsets.all(16.0),
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              if (_prefillSource != null)
                Container(
                  margin: const EdgeInsets.only(bottom: 16),
                  padding: const EdgeInsets.all(10),
                  decoration: BoxDecoration(
                    color: Colors.blue.shade50,
                    borderRadius: BorderRadius.circular(8),
                  ),
                  child: Row(
                    children: [
                      Icon(Icons.auto_fix_high, color: Colors.blue.shade800),
                      const SizedBox(width: 8),
                      Expanded(
                        child: Text('Filled in from the $_prefillSource. Check and correct before saving.'),
                      ),
                    ],
                  ),
                ),

              // Phone Number (Required)
              TextFormField(
                controller: _phoneController,
                readOnly: _isEdit,
                keyboardType: TextInputType.phone,
                decoration: const InputDecoration(
                  labelText: 'Phone Number *',
                  prefixIcon: Icon(Icons.phone),
                  border: OutlineInputBorder(),
                ),
                validator: (value) {
                  if (value == null || value.isEmpty) {
                    return 'Phone number is required';
                  }
                  if (value.length < 10) {
                    return 'Enter a valid phone number';
                  }
                  return null;
                },
              ),
              
              const SizedBox(height: 16),
              
              // Full Name
              TextFormField(
                controller: _nameController,
                decoration: const InputDecoration(
                  labelText: 'Full Name',
                  prefixIcon: Icon(Icons.person),
                  border: OutlineInputBorder(),
                ),
              ),
              
              const SizedBox(height: 16),
              
              // Date of Birth
              TextFormField(
                controller: _dobController,
                readOnly: true,
                decoration: InputDecoration(
                  labelText: 'Date of Birth',
                  helperText: _dobHint,
                  helperMaxLines: 2,
                  helperStyle: TextStyle(color: Colors.orange.shade900),
                  prefixIcon: const Icon(Icons.calendar_today),
                  border: const OutlineInputBorder(),
                  suffixIcon: IconButton(
                    icon: const Icon(Icons.edit_calendar),
                    onPressed: _selectDate,
                  ),
                ),
                onTap: _selectDate,
              ),
              
              const SizedBox(height: 16),
              
              // Gender
              DropdownButtonFormField<String>(
                initialValue: _selectedGender,
                decoration: const InputDecoration(
                  labelText: 'Gender',
                  prefixIcon: Icon(Icons.person_outline),
                  border: OutlineInputBorder(),
                ),
                items: _genders.map((gender) {
                  return DropdownMenuItem(
                    value: gender,
                    child: Text(gender),
                  );
                }).toList(),
                onChanged: (value) {
                  setState(() {
                    _selectedGender = value;
                  });
                },
              ),
              
              const SizedBox(height: 16),
              
              // Blood Group
              DropdownButtonFormField<String>(
                initialValue: _selectedBloodGroup,
                decoration: const InputDecoration(
                  labelText: 'Blood Group',
                  prefixIcon: Icon(Icons.bloodtype),
                  border: OutlineInputBorder(),
                ),
                items: _bloodGroups.map((group) {
                  return DropdownMenuItem(
                    value: group,
                    child: Text(group),
                  );
                }).toList(),
                onChanged: (value) {
                  setState(() {
                    _selectedBloodGroup = value;
                  });
                },
              ),
              
              const SizedBox(height: 16),
              
              // Emergency Contact
              TextFormField(
                controller: _emergencyContactController,
                keyboardType: TextInputType.phone,
                decoration: const InputDecoration(
                  labelText: 'Emergency Contact',
                  prefixIcon: Icon(Icons.contact_phone),
                  border: OutlineInputBorder(),
                ),
              ),
              
              const SizedBox(height: 24),
              
              // Submit Button
              ElevatedButton(
                onPressed: _isLoading ? null : _handleSubmit,
                style: ElevatedButton.styleFrom(
                  padding: const EdgeInsets.symmetric(vertical: 16),
                ),
                child: _isLoading
                    ? const SizedBox(
                        height: 20,
                        width: 20,
                        child: CircularProgressIndicator(
                          strokeWidth: 2,
                          valueColor: AlwaysStoppedAnimation<Color>(Colors.white),
                        ),
                      )
                    : Text(
                        _isEdit ? 'SAVE PATIENT' : 'CREATE PATIENT',
                        style: const TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                      ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
