import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';
import '../../../data/repositories/auth_repository.dart';
import '../../../data/models/user_model.dart';

class DoctorDashboardScreen extends StatefulWidget {
  const DoctorDashboardScreen({super.key});

  @override
  State<DoctorDashboardScreen> createState() => _DoctorDashboardScreenState();
}

class _DoctorDashboardScreenState extends State<DoctorDashboardScreen> {
  final AuthRepository _authRepository = AuthRepository();
  UserModel? _currentUser;
  bool _isLoading = true;
  final TextEditingController _patientPhoneController = TextEditingController();

  @override
  void dispose() {
    _patientPhoneController.dispose();
    super.dispose();
  }

  @override
  void initState() {
    super.initState();
    _loadUserData();
  }

  Future<void> _loadUserData() async {
    try {
      final user = await _authRepository.getCurrentUser();
      setState(() {
        _currentUser = user;
        _isLoading = false;
      });
    } catch (e) {
      setState(() => _isLoading = false);
    }
  }

  Future<void> _handleLogout() async {
    showDialog(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Logout'),
        content: const Text('Are you sure you want to logout?'),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: const Text('Cancel'),
          ),
          ElevatedButton(
            onPressed: () async {
              await _authRepository.logout();
              if (!mounted) return;
              context.go('/login');
            },
            child: const Text('Logout'),
          ),
        ],
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    if (_isLoading) {
      return const Scaffold(
        body: Center(child: CircularProgressIndicator()),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: const Text('Dashboard'),
        actions: [
          IconButton(
            icon: const Icon(Icons.logout),
            onPressed: _handleLogout,
          ),
        ],
      ),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            // Welcome Card
            Card(
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Row(
                  children: [
                    CircleAvatar(
                      radius: 30,
                      backgroundColor: Theme.of(context).colorScheme.primary,
                      child: Text(
                        _currentUser?.role.substring(0, 1).toUpperCase() ?? 'D',
                        style: const TextStyle(
                          fontSize: 24,
                          color: Colors.white,
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                    ),
                    const SizedBox(width: 16),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            'Welcome, ${_currentUser?.role ?? 'Doctor'}',
                            style: Theme.of(context).textTheme.titleLarge,
                          ),
                          const SizedBox(height: 4),
                          Text(
                            _currentUser?.phone ?? '',
                            style: Theme.of(context).textTheme.bodyMedium?.copyWith(
                                  color: Colors.grey,
                                ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),
            const SizedBox(height: 16),

            // Find a patient by phone → patient dashboard
            _buildPatientSearch(context),
            const SizedBox(height: 24),
            
            // Quick Actions
            Text(
              'Quick Actions',
              style: Theme.of(context).textTheme.titleLarge,
            ),
            const SizedBox(height: 16),
            
            // Action Buttons Grid
            GridView.count(
              shrinkWrap: true,
              physics: const NeverScrollableScrollPhysics(),
              crossAxisCount: 2,
              mainAxisSpacing: 16,
              crossAxisSpacing: 16,
              children: [
                _buildActionCard(
                  context,
                  icon: Icons.person_add,
                  title: 'New Patient',
                  subtitle: 'Register new patient',
                  color: Colors.blue,
                  onTap: () => context.push('/patient/create'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.camera_alt,
                  title: 'New Consultation',
                  subtitle: 'Capture & upload',
                  color: Colors.green,
                  onTap: () => context.push('/patient/select'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.psychology,
                  title: 'AI Diagnosis',
                  subtitle: 'Multi-image + AI',
                  color: Colors.deepPurple,
                  onTap: () => context.push('/patient/select?action=ai-diagnosis'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.people,
                  title: 'My Patients',
                  subtitle: 'View all patients',
                  color: Colors.orange,
                  onTap: () => context.push('/patients'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.description,
                  title: 'Prescriptions',
                  subtitle: 'Scan & manage',
                  color: Colors.teal,
                  onTap: () => context.push('/patient/select?action=prescription'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.document_scanner,
                  title: 'Scan Rx (Enhanced)',
                  subtitle: 'Gemini 2.5 OCR',
                  color: Colors.indigo,
                  onTap: () => context.push('/patient/select?action=doctor-scan'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.biotech,
                  title: 'Lab Results',
                  subtitle: 'Upload & view',
                  color: Colors.deepPurple,
                  onTap: () => context.push('/patient/select?action=labresult'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.history,
                  title: 'History',
                  subtitle: 'View consultations',
                  color: Colors.purple,
                  onTap: () => context.push('/patients'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.camera_alt,
                  title: 'My Prescriptions',
                  subtitle: 'Patient self-scan',
                  color: Colors.green,
                  onTap: () => context.push('/prescription/patient-scan'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.medical_information,
                  title: 'Medicine Info',
                  subtitle: 'Drug information',
                  color: Colors.blue,
                  onTap: () => context.push('/prescription/medicine-info/Paracetamol'),
                ),
                _buildActionCard(
                  context,
                  icon: Icons.chat_bubble,
                  title: 'Ask AI',
                  subtitle: 'Medicine chatbot',
                  color: Colors.pink,
                  onTap: () => context.push('/prescription/chat'),
                ),
              ],
            ),
            const SizedBox(height: 24),
            
            // Stats Section
            Text(
              'Today\'s Summary',
              style: Theme.of(context).textTheme.titleLarge,
            ),
            const SizedBox(height: 16),
            
            Row(
              children: [
                Expanded(
                  child: _buildStatCard(
                    context,
                    label: 'Patients',
                    value: '0',
                    icon: Icons.people,
                    color: Colors.blue,
                  ),
                ),
                const SizedBox(width: 16),
                Expanded(
                  child: _buildStatCard(
                    context,
                    label: 'Consultations',
                    value: '0',
                    icon: Icons.medical_services,
                    color: Colors.green,
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildPatientSearch(BuildContext context) {
    void search() {
      final phone = _patientPhoneController.text.replaceAll(RegExp(r'\D'), '');
      if (phone.length < 10) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Enter a 10-digit phone number')),
        );
        return;
      }
      FocusScope.of(context).unfocus();
      context.push('/doctor/patient-lookup', extra: phone);
    }

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text('Find patient', style: Theme.of(context).textTheme.titleMedium),
            const SizedBox(height: 8),
            Row(
              children: [
                Expanded(
                  child: TextField(
                    controller: _patientPhoneController,
                    keyboardType: TextInputType.phone,
                    textInputAction: TextInputAction.search,
                    onSubmitted: (_) => search(),
                    decoration: const InputDecoration(
                      hintText: 'Patient phone number',
                      prefixIcon: Icon(Icons.phone),
                      border: OutlineInputBorder(),
                      isDense: true,
                    ),
                  ),
                ),
                const SizedBox(width: 8),
                IconButton.filled(
                  onPressed: search,
                  icon: const Icon(Icons.search),
                  tooltip: 'Search',
                ),
              ],
            ),
            const SizedBox(height: 4),
            Text(
              'See prescriptions, vitals and records from every facility.',
              style: Theme.of(context).textTheme.bodySmall?.copyWith(color: Colors.grey[700]),
            ),
          ],
        ),
      ),
    );
  }

  Widget _buildActionCard(
    BuildContext context, {
    required IconData icon,
    required String title,
    required String subtitle,
    required Color color,
    required VoidCallback onTap,
  }) {
    return Card(
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(12),
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Icon(icon, size: 48, color: color),
              const SizedBox(height: 12),
              Text(
                title,
                style: Theme.of(context).textTheme.titleMedium,
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 4),
              Text(
                subtitle,
                style: Theme.of(context).textTheme.bodySmall,
                textAlign: TextAlign.center,
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _buildStatCard(
    BuildContext context, {
    required String label,
    required String value,
    required IconData icon,
    required Color color,
  }) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          children: [
            Icon(icon, color: color, size: 32),
            const SizedBox(height: 8),
            Text(
              value,
              style: Theme.of(context).textTheme.displaySmall,
            ),
            Text(
              label,
              style: Theme.of(context).textTheme.bodyMedium,
            ),
          ],
        ),
      ),
    );
  }
}
