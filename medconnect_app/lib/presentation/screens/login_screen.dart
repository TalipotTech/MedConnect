import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import '../../core/providers/auth_provider.dart';
import '../../core/constants/api_constants.dart';

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _formKey = GlobalKey<FormState>();
  final _phoneController = TextEditingController();
  final _passwordController = TextEditingController();
  bool _obscurePassword = true;
  String? _debugApiUrl;

  @override
  void dispose() {
    _phoneController.dispose();
    _passwordController.dispose();
    super.dispose();
  }

  Future<void> _handleLogin() async {
    // DEBUG: Show API URL being used BEFORE validation
    setState(() {
      _debugApiUrl = '${ApiConstants.baseUrl}${ApiConstants.login}';
    });
    
    if (!_formKey.currentState!.validate()) return;
    
    // print('=== DEBUG LOGIN ===');
    // print('Base URL: ${ApiConstants.baseUrl}');
    // print('Login Endpoint: ${ApiConstants.login}');
    // print('Full URL: $_debugApiUrl');
    // print('===================');

    final success = await ref.read(authStateProvider.notifier).login(
          _phoneController.text.trim(),
          _passwordController.text,
        );

    if (!mounted) return;

    if (success) {
      // Navigate to role-specific dashboard
      final user = ref.read(authStateProvider).user;
      final role = user?.role?.toLowerCase() ?? '';
      
      // Route based on user role
      switch (role) {
        case 'admin':
          context.go('/dashboard'); // Admin gets full dashboard
          break;
        case 'doctor':
          context.go('/doctor-dashboard');
          break;
        case 'pharmacy':
        case 'pharmacist':
          context.go('/pharmacy-dashboard');
          break;
        case 'lab':
          context.go('/lab-dashboard');
          break;
        case 'patient':
          context.go('/patient-dashboard');
          break;
        default:
          context.go('/dashboard'); // Fallback
      }
    } else {
      final error = ref.read(authStateProvider).error;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(error ?? 'Login failed'),
          backgroundColor: Colors.red,
        ),
      );
    }
  }

  Future<void> _quickLogin(String phone, String password, String role) async {
    _phoneController.text = phone;
    _passwordController.text = password;
    
    // DEBUG: Show API URL being used
    setState(() {
      _debugApiUrl = '${ApiConstants.baseUrl}${ApiConstants.login}';
    });
    
    // print('=== DEBUG QUICK LOGIN ($role) ===');
    // print('Base URL: ${ApiConstants.baseUrl}');
    // print('Login Endpoint: ${ApiConstants.login}');
    // print('Full URL: $_debugApiUrl');
    // print('===================');
    
    final success = await ref.read(authStateProvider.notifier).login(phone, password);

    if (!mounted) return;

    if (success) {
      // Navigate to role-specific dashboard
      final user = ref.read(authStateProvider).user;
      final userRole = user?.role?.toLowerCase() ?? '';
      
      // Route based on user role
      switch (userRole) {
        case 'admin':
          context.go('/dashboard'); // Admin gets full dashboard
          break;
        case 'doctor':
          context.go('/doctor-dashboard');
          break;
        case 'pharmacy':
        case 'pharmacist':
          context.go('/pharmacy-dashboard');
          break;
        case 'lab':
          context.go('/lab-dashboard');
          break;
        case 'patient':
          context.go('/patient-dashboard');
          break;
        default:
          context.go('/dashboard'); // Fallback
      }
    } else {
      final error = ref.read(authStateProvider).error;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text('$role login failed: ${error ?? 'Unknown error'}'),
          backgroundColor: Colors.red,
        ),
      );
    }
  }

  @override
  Widget build(BuildContext context) {
    final authState = ref.watch(authStateProvider);

    return Scaffold(
      body: SafeArea(
        child: SingleChildScrollView(
          padding: const EdgeInsets.all(24.0),
          child: Form(
            key: _formKey,
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                // PERMANENT API URL BANNER
                // Container(
                //   padding: const EdgeInsets.all(16),
                //   decoration: BoxDecoration(
                //     color: Colors.orange[100],
                //     borderRadius: BorderRadius.circular(8),
                //     border: Border.all(color: Colors.orange, width: 2),
                //   ),
                //   child: Column(
                //     crossAxisAlignment: CrossAxisAlignment.start,
                //     children: [
                //       const Row(
                //         children: [
                //           Icon(Icons.info, color: Colors.orange, size: 20),
                //           SizedBox(width: 8),
                //           Text(
                //             'DEBUG MODE - API Configuration',
                //             style: TextStyle(
                //               fontWeight: FontWeight.bold,
                //               fontSize: 14,
                //               color: Colors.orange,
                //             ),
                //           ),
                //         ],
                //       ),
                //       const SizedBox(height: 8),
                //       SelectableText(
                //         'Base: ${ApiConstants.baseUrl}',
                //         style: const TextStyle(
                //           fontSize: 11,
                //           fontFamily: 'monospace',
                //           color: Colors.black87,
                //         ),
                //       ),
                //       SelectableText(
                //         'Login: ${ApiConstants.baseUrl}${ApiConstants.login}',
                //         style: const TextStyle(
                //           fontSize: 11,
                //           fontFamily: 'monospace',
                //           color: Colors.black87,
                //           fontWeight: FontWeight.bold,
                //         ),
                //       ),
                //     ],
                //   ),
                // ),
                
                const SizedBox(height: 60),
                
                // Logo/Icon
                Center(
                  child: Image.asset(
                    'assets/images/logo-stacked.png',
                    width: 200,
                    height: 200,
                    errorBuilder: (context, error, stackTrace) {
                      // Fallback to icon if image fails to load
                      return Container(
                        width: 120,
                        height: 120,
                        decoration: BoxDecoration(
                          color: Theme.of(context).primaryColor.withOpacity(0.1),
                          shape: BoxShape.circle,
                        ),
                        child: Icon(
                          Icons.medical_services,
                          size: 60,
                          color: Theme.of(context).primaryColor,
                        ),
                      );
                    },
                  ),
                ),
                
                const SizedBox(height: 24),
                
                // Title
                Text(
                  'Suham.AI',
                  style: Theme.of(context).textTheme.headlineLarge?.copyWith(
                        fontWeight: FontWeight.bold,
                      ),
                  textAlign: TextAlign.center,
                ),
                
                const SizedBox(height: 8),
                
                Text(
                  'Doctor Login',
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        color: Colors.grey[600],
                      ),
                  textAlign: TextAlign.center,
                ),
                
                const SizedBox(height: 48),
                
                // Phone Field
                TextFormField(
                  controller: _phoneController,
                  keyboardType: TextInputType.phone,
                  decoration: const InputDecoration(
                    labelText: 'Phone Number',
                    prefixIcon: Icon(Icons.phone),
                    border: OutlineInputBorder(),
                  ),
                  validator: (value) {
                    if (value == null || value.isEmpty) {
                      return 'Please enter your phone number';
                    }
                    if (value.length < 10) {
                      return 'Please enter a valid phone number';
                    }
                    return null;
                  },
                ),
                
                const SizedBox(height: 16),
                
                // Password Field
                TextFormField(
                  controller: _passwordController,
                  obscureText: _obscurePassword,
                  decoration: InputDecoration(
                    labelText: 'Password',
                    prefixIcon: const Icon(Icons.lock),
                    suffixIcon: IconButton(
                      icon: Icon(
                        _obscurePassword ? Icons.visibility : Icons.visibility_off,
                      ),
                      onPressed: () {
                        setState(() {
                          _obscurePassword = !_obscurePassword;
                        });
                      },
                    ),
                    border: const OutlineInputBorder(),
                  ),
                  validator: (value) {
                    if (value == null || value.isEmpty) {
                      return 'Please enter your password';
                    }
                    if (value.length < 6) {
                      return 'Password must be at least 6 characters';
                    }
                    return null;
                  },
                ),
                
                const SizedBox(height: 24),
                
                // STATIC DEBUG TEXTBOX
                // Container(
                //   padding: const EdgeInsets.all(12),
                //   decoration: BoxDecoration(
                //     color: Colors.red[50],
                //     border: Border.all(color: Colors.red, width: 2),
                //     borderRadius: BorderRadius.circular(8),
                //   ),
                //   child: Column(
                //     crossAxisAlignment: CrossAxisAlignment.start,
                //     children: [
                //       const Row(
                //         children: [
                //           Icon(Icons.bug_report, color: Colors.red, size: 18),
                //           SizedBox(width: 8),
                //           Text(
                //             'DEBUG INFO',
                //             style: TextStyle(
                //               fontWeight: FontWeight.bold,
                //               color: Colors.red,
                //               fontSize: 13,
                //             ),
                //           ),
                //         ],
                //       ),
                //       const SizedBox(height: 8),
                //       SelectableText(
                //         'Base URL: ${ApiConstants.baseUrl}',
                //         style: const TextStyle(
                //           fontSize: 10,
                //           fontFamily: 'monospace',
                //           color: Colors.black87,
                //         ),
                //       ),
                //       const SizedBox(height: 4),
                //       SelectableText(
                //         'Login URL: ${ApiConstants.baseUrl}${ApiConstants.login}',
                //         style: const TextStyle(
                //           fontSize: 10,
                //           fontFamily: 'monospace',
                //           color: Colors.black87,
                //           fontWeight: FontWeight.bold,
                //         ),
                //       ),
                //       if (_debugApiUrl != null) ...[
                //         const SizedBox(height: 4),
                //         Container(
                //           padding: const EdgeInsets.all(8),
                //           color: Colors.yellow[100],
                //           child: SelectableText(
                //             'LAST CALL: $_debugApiUrl',
                //             style: const TextStyle(
                //               fontSize: 10,
                //               fontFamily: 'monospace',
                //               color: Colors.red,
                //               fontWeight: FontWeight.bold,
                //             ),
                //           ),
                //         ),
                //       ],
                //     ],
                //   ),
                // ),
                
                const SizedBox(height: 16),
                
                // Login Button
                ElevatedButton(
                  onPressed: authState.isLoading ? null : _handleLogin,
                  style: ElevatedButton.styleFrom(
                    padding: const EdgeInsets.symmetric(vertical: 16),
                  ),
                  child: authState.isLoading
                      ? const SizedBox(
                          height: 20,
                          width: 20,
                          child: CircularProgressIndicator(
                            strokeWidth: 2,
                            valueColor: AlwaysStoppedAnimation<Color>(Colors.white),
                          ),
                        )
                      : const Text(
                          'LOGIN',
                          style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                        ),
                ),
                
                const SizedBox(height: 24),
                
                // DEBUG: Display API URL
                // if (_debugApiUrl != null)
                //   Container(
                //     padding: const EdgeInsets.all(12),
                //     margin: const EdgeInsets.only(bottom: 16),
                //     decoration: BoxDecoration(
                //       color: Colors.blue[50],
                //       borderRadius: BorderRadius.circular(8),
                //       border: Border.all(color: Colors.blue[200]!),
                //     ),
                //     child: Column(
                //       crossAxisAlignment: CrossAxisAlignment.start,
                //       children: [
                //         const Row(
                //           children: [
                //             Icon(Icons.api, size: 16, color: Colors.blue),
                //             SizedBox(width: 8),
                //             Text(
                //               'DEBUG: API URL',
                //               style: TextStyle(
                //                 fontSize: 12,
                //                 fontWeight: FontWeight.bold,
                //                 color: Colors.blue,
                //               ),
                //             ),
                //           ],
                //         ),
                //         const SizedBox(height: 8),
                //         SelectableText(
                //           _debugApiUrl!,
                //           style: const TextStyle(
                //             fontSize: 11,
                //             fontFamily: 'monospace',
                //             color: Colors.black87,
                //           ),
                //         ),
                //       ],
                //     ),
                //   ),
                
                // Quick Login Section (Testing Only)
                Container(
                  padding: const EdgeInsets.all(16),
                  decoration: BoxDecoration(
                    color: Colors.grey[100],
                    borderRadius: BorderRadius.circular(12),
                    border: Border.all(color: Colors.grey[300]!),
                  ),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Row(
                        children: [
                          Icon(Icons.science, size: 16, color: Colors.grey[600]),
                          const SizedBox(width: 8),
                          Text(
                            'Quick Login (Testing)',
                            style: TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.bold,
                              color: Colors.grey[600],
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 12),
                      // Row 1: Doctor & Pharmacy
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: authState.isLoading 
                                  ? null 
                                  : () => _quickLogin('9876543210', 'Doctor@123', 'Doctor'),
                              icon: const Icon(Icons.medical_services, size: 16),
                              label: const Text('Doctor', style: TextStyle(fontSize: 12)),
                              style: OutlinedButton.styleFrom(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                              ),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: authState.isLoading 
                                  ? null 
                                  : () => _quickLogin('9876543212', 'Pharmacy@123', 'Pharmacy'),
                              icon: const Icon(Icons.local_pharmacy, size: 16),
                              label: const Text('Pharmacy', style: TextStyle(fontSize: 12)),
                              style: OutlinedButton.styleFrom(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                              ),
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      // Row 2: Admin & Lab
                      Row(
                        children: [
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: authState.isLoading 
                                  ? null 
                                  : () => _quickLogin('+919900000001', 'AdminTest@123', 'Admin'),
                              icon: const Icon(Icons.admin_panel_settings, size: 16),
                              label: const Text('Admin', style: TextStyle(fontSize: 12)),
                              style: OutlinedButton.styleFrom(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                                foregroundColor: Colors.purple,
                              ),
                            ),
                          ),
                          const SizedBox(width: 8),
                          Expanded(
                            child: OutlinedButton.icon(
                              onPressed: authState.isLoading 
                                  ? null 
                                  : () => _quickLogin('+918800000001', 'LabTest@123', 'Lab'),
                              icon: const Icon(Icons.biotech, size: 16),
                              label: const Text('Lab', style: TextStyle(fontSize: 12)),
                              style: OutlinedButton.styleFrom(
                                padding: const EdgeInsets.symmetric(vertical: 8),
                                foregroundColor: Colors.teal,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
                
                const SizedBox(height: 16),
                
                // Register Link
                TextButton(
                  onPressed: () => context.go('/register'),
                  child: const Text('Don\'t have an account? Register'),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
