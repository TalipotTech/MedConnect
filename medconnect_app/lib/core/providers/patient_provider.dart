import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/patient_model.dart';
import '../../data/repositories/patient_repository.dart';

// Patient Repository Provider
final patientRepositoryProvider = Provider<PatientRepository>((ref) {
  return PatientRepository();
});

// Patient List Provider
final patientListProvider = StateNotifierProvider<PatientListNotifier, AsyncValue<List<PatientModel>>>((ref) {
  return PatientListNotifier(ref.read(patientRepositoryProvider));
});

class PatientListNotifier extends StateNotifier<AsyncValue<List<PatientModel>>> {
  final PatientRepository _repository;

  PatientListNotifier(this._repository) : super(const AsyncValue.loading()) {
    loadPatients();
  }

  Future<void> loadPatients() async {
    state = const AsyncValue.loading();
    try {
      // Use empty string to get all patients (backend will handle this)
      final patients = await _repository.searchPatients(query: '');
      state = AsyncValue.data(patients);
    } catch (e, stack) {
      state = AsyncValue.error(e, stack);
    }
  }

  Future<PatientModel?> createPatient(PatientCreateRequest request) async {
    try {
      final patient = await _repository.createPatient(request);
      
      // Reload the list
      await loadPatients();
      
      return patient;
    } catch (e) {
      return null;
    }
  }

  Future<void> searchByPhone(String phone) async {
    state = const AsyncValue.loading();
    try {
      final patients = await _repository.searchPatients(phone: phone);
      state = AsyncValue.data(patients);
    } catch (e, stack) {
      state = AsyncValue.error(e, stack);
    }
  }
}
