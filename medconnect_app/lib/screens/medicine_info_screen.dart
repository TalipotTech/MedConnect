import 'package:flutter/material.dart';
import 'dart:convert';
import '../core/network/api_client.dart';

class MedicineInfoScreen extends StatefulWidget {
  final String medicineName;
  final int? patientAge;

  const MedicineInfoScreen({
    Key? key,
    required this.medicineName,
    this.patientAge,
  }) : super(key: key);

  @override
  State<MedicineInfoScreen> createState() => _MedicineInfoScreenState();
}

class _MedicineInfoScreenState extends State<MedicineInfoScreen> {
  bool _isLoading = true;
  Map<String, dynamic>? _medicineInfo;
  String? _error;

  @override
  void initState() {
    super.initState();
    _loadMedicineInfo();
  }

  Future<void> _loadMedicineInfo() async {
    setState(() {
      _isLoading = true;
      _error = null;
    });

    try {
      final apiClient = ApiClient();
      final queryParams = widget.patientAge != null 
          ? {'patientAge': widget.patientAge.toString()}
          : <String, dynamic>{};
          
      final response = await apiClient.get(
        '/v1/prescription-scans/medicine/${Uri.encodeComponent(widget.medicineName)}',
        queryParameters: queryParams,
      );

      if (response.statusCode == 200) {
        final responseData = response.data;
        
        // Handle both direct data and nested data structure
        final medicineData = responseData is Map<String, dynamic>
            ? (responseData['data'] ?? responseData)
            : responseData;
        
        setState(() {
          _medicineInfo = medicineData is Map<String, dynamic> ? medicineData : null;
          _isLoading = false;
          
          if (_medicineInfo == null) {
            _error = 'Invalid response format';
          }
        });
      } else {
        throw Exception('Failed to load medicine information');
      }
    } catch (e) {
      setState(() {
        _error = e.toString();
        _isLoading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.medicineName),
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
      body: _isLoading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(
                  child: Padding(
                    padding: const EdgeInsets.all(16.0),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        Icon(Icons.error_outline, size: 64, color: Colors.red),
                        const SizedBox(height: 16),
                        Text(
                          'Failed to load information',
                          style: Theme.of(context).textTheme.titleMedium,
                        ),
                        const SizedBox(height: 8),
                        Text(
                          _error!,
                          style: Theme.of(context).textTheme.bodySmall,
                          textAlign: TextAlign.center,
                        ),
                        const SizedBox(height: 16),
                        ElevatedButton(
                          onPressed: _loadMedicineInfo,
                          child: const Text('Retry'),
                        ),
                      ],
                    ),
                  ),
                )
              : _medicineInfo == null
                  ? const Center(
                      child: Text('No medicine information available'),
                    )
                  : SingleChildScrollView(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      // Header Card
                      Card(
                        color: Colors.blue.shade50,
                        child: Padding(
                          padding: const EdgeInsets.all(16),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                _medicineInfo!['name'] ?? widget.medicineName,
                                style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                                  fontWeight: FontWeight.bold,
                                ),
                              ),
                              if (_medicineInfo!['genericName'] != null) ...[
                                const SizedBox(height: 4),
                                Text(
                                  'Generic: ${_medicineInfo!['genericName']}',
                                  style: TextStyle(
                                    color: Colors.blue.shade900,
                                    fontStyle: FontStyle.italic,
                                  ),
                                ),
                              ],
                            ],
                          ),
                        ),
                      ),

                      const SizedBox(height: 16),

                      // Description
                      if (_medicineInfo!['description'] != null) ...[
                        _buildSectionCard(
                          'What is it for?',
                          Icons.info_outline,
                          Colors.blue,
                          [Text(_medicineInfo!['description'])],
                        ),
                        const SizedBox(height: 16),
                      ],

                      // Dosage by Age
                      if (_medicineInfo!['dosageByAge'] != null) ...[
                        _buildDosageCard(_medicineInfo!['dosageByAge']),
                        const SizedBox(height: 16),
                      ],

                      // Side Effects
                      if (_medicineInfo!['sideEffects'] != null && 
                          (_medicineInfo!['sideEffects'] as List).isNotEmpty) ...[
                        _buildSectionCard(
                          'Possible Side Effects',
                          Icons.warning_amber_rounded,
                          Colors.orange,
                          (_medicineInfo!['sideEffects'] as List).map((effect) =>
                            Padding(
                              padding: const EdgeInsets.only(bottom: 8),
                              child: Row(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text('• ', style: TextStyle(fontSize: 20)),
                                  Expanded(child: Text(effect)),
                                ],
                              ),
                            ),
                          ).toList(),
                        ),
                        const SizedBox(height: 16),
                      ],

                      // Warnings
                      if (_medicineInfo!['warnings'] != null &&
                          (_medicineInfo!['warnings'] as List).isNotEmpty) ...[
                        _buildSectionCard(
                          'Important Warnings',
                          Icons.error_outline,
                          Colors.red,
                          (_medicineInfo!['warnings'] as List).map((warning) =>
                            Padding(
                              padding: const EdgeInsets.only(bottom: 8),
                              child: Row(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text('⚠️ ', style: TextStyle(fontSize: 16)),
                                  Expanded(child: Text(warning)),
                                ],
                              ),
                            ),
                          ).toList(),
                        ),
                        const SizedBox(height: 16),
                      ],

                      // Interactions
                      if (_medicineInfo!['interactions'] != null &&
                          (_medicineInfo!['interactions'] as List).isNotEmpty) ...[
                        _buildSectionCard(
                          'Drug Interactions',
                          Icons.swap_horiz,
                          Colors.purple,
                          (_medicineInfo!['interactions'] as List).map((interaction) =>
                            Padding(
                              padding: const EdgeInsets.only(bottom: 8),
                              child: Row(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  const Text('• ', style: TextStyle(fontSize: 20)),
                                  Expanded(child: Text(interaction)),
                                ],
                              ),
                            ),
                          ).toList(),
                        ),
                        const SizedBox(height: 16),
                      ],

                      // Storage Instructions
                      if (_medicineInfo!['storageInstructions'] != null) ...[
                        _buildSectionCard(
                          'Storage Instructions',
                          Icons.store,
                          Colors.green,
                          [Text(_medicineInfo!['storageInstructions'])],
                        ),
                        const SizedBox(height: 16),
                      ],

                      // Disclaimer
                      Card(
                        color: Colors.amber.shade50,
                        child: Padding(
                          padding: const EdgeInsets.all(16),
                          child: Row(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Icon(Icons.info, color: Colors.amber.shade900),
                              const SizedBox(width: 12),
                              Expanded(
                                child: Text(
                                  'This information is for educational purposes only. '
                                  'Always consult your doctor or pharmacist before taking any medication.',
                                  style: TextStyle(
                                    color: Colors.amber.shade900,
                                    fontSize: 12,
                                  ),
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    ],
                  ),
                ),
    );
  }

  Widget _buildSectionCard(String title, IconData icon, Color color, List<Widget> children) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon, color: color),
                const SizedBox(width: 8),
                Text(
                  title,
                  style: const TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ],
            ),
            const Divider(),
            ...children,
          ],
        ),
      ),
    );
  }

  Widget _buildDosageCard(Map<String, dynamic> dosageByAge) {
    final ageGroups = [
      {'key': 'infant', 'label': 'Infant (0-2 years)', 'icon': Icons.child_care},
      {'key': 'child', 'label': 'Child (2-12 years)', 'icon': Icons.face},
      {'key': 'teen', 'label': 'Teen (12-18 years)', 'icon': Icons.person},
      {'key': 'adult', 'label': 'Adult (18-65 years)', 'icon': Icons.person_outline},
      {'key': 'elderly', 'label': 'Elderly (65+ years)', 'icon': Icons.elderly},
      {'key': 'pregnant', 'label': 'Pregnant Women', 'icon': Icons.pregnant_woman},
      {'key': 'breastfeeding', 'label': 'Breastfeeding', 'icon': Icons.baby_changing_station},
    ];

    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(Icons.medical_services, color: Colors.green),
                const SizedBox(width: 8),
                const Text(
                  'Dosage by Age Group',
                  style: TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                  ),
                ),
              ],
            ),
            const Divider(),
            ...ageGroups.where((group) => dosageByAge[group['key']] != null).map((group) =>
              Padding(
                padding: const EdgeInsets.symmetric(vertical: 8),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Icon(group['icon'] as IconData, size: 20, color: Colors.grey[600]),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            group['label'] as String,
                            style: const TextStyle(fontWeight: FontWeight.w500),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            dosageByAge[group['key']],
                            style: TextStyle(color: Colors.grey[700]),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ).toList(),
          ],
        ),
      ),
    );
  }
}
