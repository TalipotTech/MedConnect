import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/prescription_models.dart';
import '../../data/models/enhanced_medicine_models.dart';
import '../../data/repositories/prescription_repository.dart';
import 'enhanced_medicine_detail_screen.dart';

class MedicineInfoDialog extends ConsumerStatefulWidget {
  final String medicineName;
  final int? patientAge;

  const MedicineInfoDialog({
    super.key,
    required this.medicineName,
    this.patientAge,
  });

  @override
  ConsumerState<MedicineInfoDialog> createState() => _MedicineInfoDialogState();
}

class _MedicineInfoDialogState extends ConsumerState<MedicineInfoDialog> {
  bool _showEnhanced = false;
  String _selectedModel = 'haiku'; // Default to budget model
  List<Map<String, dynamic>> _availableModels = [];
  bool _isLoadingModels = true;
  bool _isRefreshing = false;
  int _refreshKey = 0; // Key to force child widget rebuild

  @override
  void initState() {
    super.initState();
    _loadAvailableModels();
  }

  Future<void> _loadAvailableModels() async {
    try {
      final repository = ref.read(prescriptionRepositoryProvider);
      final models = await repository.getAvailableModels();
      if (mounted) {
        setState(() {
          _availableModels = models;
          _isLoadingModels = false;
        });
      }
    } catch (e) {
      // If loading fails, use default models
      if (mounted) {
        setState(() {
          _availableModels = [
            {'type': 'ClaudeHaiku', 'name': 'haiku', 'description': 'Budget'},
            {'type': 'GeminiFlash', 'name': 'gemini-flash', 'description': 'Free'},
          ];
          _isLoadingModels = false;
        });
      }
    }
  }

  String _getModelDisplayName(String modelType) {
    switch (modelType.toLowerCase()) {
      case 'claudehaiku':
        return 'Haiku (Budget)';
      case 'claudesonnet':
        return 'Sonnet (Mid)';
      case 'claudeopus':
        return 'Opus (Premium)';
      case 'geminiflash':
        return 'Gemini Flash';
      case 'geminipro':
        return 'Gemini Pro';
      default:
        return modelType;
    }
  }

  String _modelTypeToKey(String modelType) {
    switch (modelType.toLowerCase()) {
      case 'claudehaiku':
        return 'haiku';
      case 'claudesonnet':
        return 'sonnet';
      case 'claudeopus':
        return 'opus';
      case 'geminiflash':
        return 'gemini-flash';
      case 'geminipro':
        return 'gemini-pro';
      default:
        return 'haiku';
    }
  }

  Future<void> _handleRefresh() async {
    setState(() {
      _isRefreshing = true;
    });

    try {
      // Increment refresh key to force child widget rebuild with forceRefresh
      setState(() {
        _refreshKey++;
      });
      
      // Show success message
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(
            content: Text('Refreshing from AI...'),
            backgroundColor: Colors.blue,
            duration: Duration(seconds: 1),
          ),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text('Refresh failed: $e'),
            backgroundColor: Colors.red,
            duration: const Duration(seconds: 3),
          ),
        );
      }
    } finally {
      if (mounted) {
        setState(() {
          _isRefreshing = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.medicineName),
        actions: [
          // Refresh button
          IconButton(
            icon: _isRefreshing 
              ? const SizedBox(
                  width: 20,
                  height: 20,
                  child: CircularProgressIndicator(
                    strokeWidth: 2,
                    color: Colors.white,
                  ),
                )
              : const Icon(Icons.refresh),
            onPressed: _isRefreshing ? null : _handleRefresh,
            tooltip: 'Refresh (bypass cache)',
          ),
          // Model selection dropdown
          if (!_isLoadingModels && _availableModels.isNotEmpty)
            Container(
              margin: const EdgeInsets.only(right: 8),
              padding: const EdgeInsets.symmetric(horizontal: 8),
              decoration: BoxDecoration(
                color: Colors.white.withOpacity(0.2),
                borderRadius: BorderRadius.circular(8),
              ),
              child: DropdownButton<String>(
                value: _selectedModel,
                dropdownColor: Colors.white,
                underline: Container(),
                icon: const Icon(Icons.arrow_drop_down, color: Colors.white),
                style: const TextStyle(color: Colors.white, fontSize: 12),
                items: _availableModels.where((model) => model['type'] != null).map((model) {
                  final modelType = model['type'] as String;
                  final modelKey = _modelTypeToKey(modelType);
                  return DropdownMenuItem<String>(
                    value: modelKey,
                    child: Text(
                      _getModelDisplayName(modelType),
                      style: const TextStyle(fontSize: 12, color: Colors.black),
                    ),
                  );
                }).toList(),
                onChanged: (String? newValue) {
                  if (newValue != null) {
                    setState(() {
                      _selectedModel = newValue;
                    });
                  }
                },
              ),
            ),
          // Toggle button
          Container(
            margin: const EdgeInsets.only(right: 8),
            padding: const EdgeInsets.symmetric(horizontal: 4),
            decoration: BoxDecoration(
              color: Colors.black.withOpacity(0.2),
              borderRadius: BorderRadius.circular(8),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  'Basic',
                  style: TextStyle(
                    color: !_showEnhanced ? Colors.black : Colors.black54,
                    fontSize: 13,
                    fontWeight: !_showEnhanced ? FontWeight.bold : FontWeight.normal,
                  ),
                ),
                Switch(
                  value: _showEnhanced,
                  onChanged: (value) {
                    setState(() {
                      _showEnhanced = value;
                    });
                  },
                  activeColor: Colors.white,
                  activeTrackColor: Colors.green,
                  inactiveThumbColor: Colors.white,
                  inactiveTrackColor: Colors.white30,
                ),
                Text(
                  'Enhanced',
                  style: TextStyle(
                    color: _showEnhanced ? Colors.black : Colors.black54,
                    fontSize: 13,
                    fontWeight: _showEnhanced ? FontWeight.bold : FontWeight.normal,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
      body: _showEnhanced
          ? _EnhancedMedicineInfoView(
              key: ValueKey('enhanced_$_refreshKey'),
              medicineName: widget.medicineName,
              patientAge: widget.patientAge,
              selectedModel: _selectedModel,
              forceRefresh: _refreshKey > 0,
            )
          : _BasicMedicineInfoView(
              key: ValueKey('basic_$_refreshKey'),
              medicineName: widget.medicineName,
              patientAge: widget.patientAge,
              selectedModel: _selectedModel,
              forceRefresh: _refreshKey > 0,
            ),
    );
  }
}

class _BasicMedicineInfoView extends ConsumerStatefulWidget {
  final String medicineName;
  final int? patientAge;
  final String selectedModel;
  final bool forceRefresh;

  const _BasicMedicineInfoView({
    super.key,
    required this.medicineName,
    this.patientAge,
    required this.selectedModel,
    this.forceRefresh = false,
  });

  @override
  ConsumerState<_BasicMedicineInfoView> createState() =>
      _BasicMedicineInfoViewState();
}

class _BasicMedicineInfoViewState
    extends ConsumerState<_BasicMedicineInfoView> {
  late Future<dynamic> _medicineInfoFuture;
  late String _currentModel;

  @override
  void initState() {
    super.initState();
    _currentModel = widget.selectedModel;
    _loadMedicineInfo();
  }

  @override
  void didUpdateWidget(_BasicMedicineInfoView oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.selectedModel != widget.selectedModel) {
      _currentModel = widget.selectedModel;
      _loadMedicineInfo();
    }
  }

  void _loadMedicineInfo() {
    final repository = ref.read(prescriptionRepositoryProvider);
    setState(() {
      _medicineInfoFuture = repository.getMedicineInfoWithModel(
        widget.medicineName,
        patientAge: widget.patientAge,
        model: widget.selectedModel,
        forceRefresh: widget.forceRefresh,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder<dynamic>(
      future: _medicineInfoFuture,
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
                  'Error loading medicine information',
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
                  onPressed: _loadMedicineInfo,
                  child: const Text('Retry'),
                ),
              ],
            ),
          );
        }

        final medicineInfo = snapshot.data!;
        final originalDataLength = medicineInfo.toString().length;

        return SingleChildScrollView(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // Data size indicator
              Container(
                margin: const EdgeInsets.only(bottom: 8),
                padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                decoration: BoxDecoration(
                  color: Colors.blue.shade100,
                  borderRadius: BorderRadius.circular(20),
                  border: Border.all(color: Colors.blue.shade300),
                ),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(Icons.data_usage, size: 16, color: Colors.blue.shade700),
                    const SizedBox(width: 6),
                    Text(
                      'Response Data: $originalDataLength characters',
                      style: TextStyle(
                        fontSize: 12,
                        color: Colors.blue.shade900,
                        fontWeight: FontWeight.w500,
                      ),
                    ),
                  ],
                ),
              ),
              // Cache status indicator
              if (medicineInfo['_cached'] == true)
                Container(
                  margin: const EdgeInsets.only(bottom: 8),
                  padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                  decoration: BoxDecoration(
                    color: Colors.orange.shade100,
                    borderRadius: BorderRadius.circular(20),
                    border: Border.all(color: Colors.orange.shade300),
                  ),
                  child: Row(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      Icon(Icons.cached, size: 16, color: Colors.orange.shade700),
                      const SizedBox(width: 6),
                      Text(
                        'Cached data • Tap refresh for fresh AI analysis',
                        style: TextStyle(
                          fontSize: 12,
                          color: Colors.orange.shade900,
                          fontWeight: FontWeight.w500,
                        ),
                      ),
                    ],
                  ),
                ),
              // Header Card
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        medicineInfo['name'] ?? medicineInfo['genericName'] ?? widget.medicineName,
                        style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                              fontWeight: FontWeight.bold,
                            ),
                      ),
                      if (medicineInfo['genericName'] != null && medicineInfo['name'] != null) ...[
                        const SizedBox(height: 4),
                        Text(
                          'Generic: ${medicineInfo['genericName']}',
                          style: Theme.of(context).textTheme.titleMedium?.copyWith(
                                color: Colors.grey[700],
                              ),
                        ),
                      ],
                      if (medicineInfo['brandNames'] != null && medicineInfo['brandNames'] is List) ...[
                        const SizedBox(height: 4),
                        Text(
                          'Brand Names: ${(medicineInfo['brandNames'] as List).join(', ')}',
                          style: Theme.of(context).textTheme.titleSmall?.copyWith(
                            color: Colors.grey[700],
                          ),
                        ),
                      ],
                      if (medicineInfo['description'] != null) ...[
                        const SizedBox(height: 12),
                        Text(medicineInfo['description']),
                      ],
                      if (medicineInfo['therapeuticClass'] != null) ...[
                        const SizedBox(height: 12),
                        Row(
                          children: [
                            const Text('Therapeutic Class: ', style: TextStyle(fontWeight: FontWeight.bold)),
                            Expanded(child: Text(medicineInfo['therapeuticClass'])),
                          ],
                        ),
                      ],
                      if (medicineInfo['pharmacologicalClass'] != null) ...[
                        const SizedBox(height: 4),
                        Row(
                          children: [
                            const Text('Pharmacological Class: ', style: TextStyle(fontWeight: FontWeight.bold)),
                            Expanded(child: Text(medicineInfo['pharmacologicalClass'])),
                          ],
                        ),
                      ],
                      if (medicineInfo['mechanism'] != null) ...[
                        const SizedBox(height: 12),
                        const Text('Mechanism of Action:', style: TextStyle(fontWeight: FontWeight.bold)),
                        const SizedBox(height: 4),
                        Text(medicineInfo['mechanism']),
                      ],
                      if (medicineInfo['indications'] != null && medicineInfo['indications'] is List) ...[
                        const SizedBox(height: 12),
                        const Text('Indications:', style: TextStyle(fontWeight: FontWeight.bold)),
                        const SizedBox(height: 4),
                        ...(medicineInfo['indications'] as List).map((indication) => 
                          Padding(
                            padding: const EdgeInsets.only(left: 8, bottom: 4),
                            child: Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                const Text('• '),
                                Expanded(child: Text(indication.toString())),
                              ],
                            ),
                          ),
                        ),
                      ],
                      if (medicineInfo['offlabelUses'] != null && medicineInfo['offlabelUses'] is List && (medicineInfo['offlabelUses'] as List).isNotEmpty) ...[
                        const SizedBox(height: 12),
                        const Text('Off-Label Uses:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.orange)),
                        const SizedBox(height: 4),
                        ...(medicineInfo['offlabelUses'] as List).map((use) => 
                          Padding(
                            padding: const EdgeInsets.only(left: 8, bottom: 4),
                            child: Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                const Text('• '),
                                Expanded(child: Text(use.toString())),
                              ],
                            ),
                          ),
                        ),
                      ],
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),

              // Dosage Information
              if (medicineInfo['dosage'] != null) ...[
                _buildSectionHeader(context, 'Dosage'),
                _buildDosageInfo(context, medicineInfo['dosage']),
                const SizedBox(height: 16),
              ],

              // Side Effects
              if (medicineInfo['sideEffects'] != null) ...[
                _buildSectionHeader(context, 'Side Effects'),
                _buildSideEffects(context, medicineInfo['sideEffects']),
                const SizedBox(height: 16),
              ],

              // Warnings
              if (medicineInfo['warnings'] != null) ...[
                _buildSectionHeader(context, 'Warnings', Colors.red),
                _buildWarnings(context, medicineInfo['warnings']),
                const SizedBox(height: 16),
              ],

              // Drug Interactions
              if (medicineInfo['drugInteractions'] != null) ...[
                _buildSectionHeader(context, 'Drug Interactions'),
                _buildDrugInteractions(context, medicineInfo['drugInteractions']),
                const SizedBox(height: 16),
              ],

              // Contraindications
              if (medicineInfo['contraindications'] != null) ...[
                _buildSectionHeader(context, 'Contraindications'),
                _buildListCard(context, medicineInfo['contraindications']),
                const SizedBox(height: 16),
              ],

              // Pregnancy & Lactation Safety
              if (medicineInfo['pregnancySafety'] != null ||
                  medicineInfo['lactationSafety'] != null) ...[
                _buildSectionHeader(context, 'Pregnancy & Lactation'),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        if (medicineInfo['pregnancySafety'] != null) ...[
                          const Text(
                            'Pregnancy:',
                            style: TextStyle(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 4),
                          Text(_extractStringValue(medicineInfo['pregnancySafety'])),
                          const SizedBox(height: 12),
                        ],
                        if (medicineInfo['lactationSafety'] != null) ...[
                          const Text(
                            'Lactation:',
                            style: TextStyle(fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 4),
                          Text(_extractStringValue(medicineInfo['lactationSafety'])),
                        ],
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 16),
              ],

              // Storage
              if (medicineInfo['storage'] != null) ...[
                _buildSectionHeader(context, 'Storage'),
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Text(_extractStringValue(medicineInfo['storage'])),
                  ),
                ),
                const SizedBox(height: 16),
              ],
            ],
          ),
        );
      },
    );
  }

  Widget _buildSectionHeader(BuildContext context, String title,
      [Color? color]) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Text(
        title,
        style: Theme.of(context).textTheme.titleLarge?.copyWith(
              fontWeight: FontWeight.bold,
              color: color,
            ),
      ),
    );
  }

  Widget _buildDosageCard(BuildContext context, Map<String, dynamic> dosageByAge) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (dosageByAge['infant'] != null)
              _buildDosageRow('Infant (0-2 years)', dosageByAge['infant']),
            if (dosageByAge['child'] != null)
              _buildDosageRow('Child (2-12 years)', dosageByAge['child']),
            if (dosageByAge['teen'] != null)
              _buildDosageRow('Teen (12-18 years)', dosageByAge['teen']),
            if (dosageByAge['adult'] != null)
              _buildDosageRow('Adult (18-65 years)', dosageByAge['adult']),
            if (dosageByAge['elderly'] != null)
              _buildDosageRow('Elderly (>65 years)', dosageByAge['elderly']),
            if (dosageByAge['pregnant'] != null)
              _buildDosageRow('Pregnant', dosageByAge['pregnant']),
            if (dosageByAge['breastfeeding'] != null)
              _buildDosageRow('Breastfeeding', dosageByAge['breastfeeding']),
          ],
        ),
      ),
    );
  }

  Widget _buildDosageRow(String label, String dosage) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            label,
            style: const TextStyle(
              fontWeight: FontWeight.bold,
              fontSize: 14,
            ),
          ),
          const SizedBox(height: 4),
          Text(dosage),
          const Divider(),
        ],
      ),
    );
  }

  // Helper method to extract string from either string or object
  String _extractStringValue(dynamic value) {
    if (value is String) return value;
    if (value is Map) {
      // Try common fields
      return value['recommendation'] ?? value['safety'] ?? value['description'] ?? value.toString();
    }
    return value?.toString() ?? '';
  }

  // Build dosage information (handles both simplified and full formats)
  Widget _buildDosageInfo(BuildContext context, dynamic dosage) {
    if (dosage is String) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Text(dosage),
        ),
      );
    }
    
    if (dosage is Map) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (dosage['standardDose'] != null)
                _buildInfoRow('Standard Dose', dosage['standardDose']),
              if (dosage['frequency'] != null)
                _buildInfoRow('Frequency', dosage['frequency']),
              if (dosage['duration'] != null)
                _buildInfoRow('Duration', dosage['duration']),
            ],
          ),
        ),
      );
    }
    
    return const SizedBox.shrink();
  }

  // Build side effects (handles both array and object with common/severe)
  Widget _buildSideEffects(BuildContext context, dynamic sideEffects) {
    if (sideEffects is Map) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (sideEffects['common'] != null) ...[
                const Text('Common:', style: TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['common']),
                const SizedBox(height: 12),
              ],
              if (sideEffects['severe'] != null) ...[
                const Text('Severe:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.red)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['severe']),
              ],
            ],
          ),
        ),
      );
    }
    
    return _buildListCard(context, sideEffects);
  }

  // Build warnings list
  Widget _buildWarnings(BuildContext context, dynamic warnings) {
    return Card(
      color: Colors.red[50],
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: _buildListItems(warnings, icon: Icons.warning, color: Colors.red[900]),
        ),
      ),
    );
  }

  // Build drug interactions (handles both array of objects and array of strings)
  Widget _buildDrugInteractions(BuildContext context, dynamic interactions) {
    if (interactions is! List) return const SizedBox.shrink();
    
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: (interactions as List).map((interaction) {
            if (interaction is Map) {
              return Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      interaction['drug'] ?? '',
                      style: const TextStyle(fontWeight: FontWeight.bold),
                    ),
                    if (interaction['severity'] != null)
                      Text(
                        'Severity: ${interaction['severity']}',
                        style: TextStyle(
                          color: interaction['severity'] == 'Major' ? Colors.red : Colors.orange,
                          fontSize: 12,
                        ),
                      ),
                    if (interaction['effect'] != null)
                      Text(interaction['effect']),
                    const Divider(),
                  ],
                ),
              );
            }
            return Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('• '),
                  Expanded(child: Text(interaction.toString())),
                ],
              ),
            );
          }).toList(),
        ),
      ),
    );
  }

  // Generic list card builder
  Widget _buildListCard(BuildContext context, dynamic items) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: _buildListItems(items),
        ),
      ),
    );
  }

  // Build list items with optional icon
  List<Widget> _buildListItems(dynamic items, {IconData? icon, Color? color}) {
    if (items is! List) return [];
    
    return (items as List).map((item) {
      return Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (icon != null) ...[
              Icon(icon, size: 20, color: color),
              const SizedBox(width: 8),
            ] else
              const Text('• '),
            Expanded(
              child: Text(
                item.toString(),
                style: color != null ? TextStyle(color: color, fontWeight: FontWeight.w500) : null,
              ),
            ),
          ],
        ),
      );
    }).toList();
  }

  // Build info row (key-value pair)
  Widget _buildInfoRow(String label, dynamic value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '$label: ',
            style: const TextStyle(fontWeight: FontWeight.bold),
          ),
          Expanded(child: Text(_extractStringValue(value))),
        ],
      ),
    );
  }
}

// Enhanced Medicine Info View with model selection
class _EnhancedMedicineInfoView extends ConsumerStatefulWidget {
  final String medicineName;
  final int? patientAge;
  final String selectedModel;
  final bool forceRefresh;

  const _EnhancedMedicineInfoView({
    super.key,
    required this.medicineName,
    this.patientAge,
    required this.selectedModel,
    this.forceRefresh = false,
  });

  @override
  ConsumerState<_EnhancedMedicineInfoView> createState() =>
      _EnhancedMedicineInfoViewState();
}

class _EnhancedMedicineInfoViewState
    extends ConsumerState<_EnhancedMedicineInfoView> with SingleTickerProviderStateMixin {
  late Future<dynamic> _medicineInfoFuture;
  late String _currentModel;
  late TabController _tabController;

  @override
  void initState() {
    super.initState();
    _currentModel = widget.selectedModel;
    _tabController = TabController(length: 4, vsync: this);
    _loadMedicineInfo();
  }

  @override
  void dispose() {
    _tabController.dispose();
    super.dispose();
  }

  @override
  void didUpdateWidget(_EnhancedMedicineInfoView oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (oldWidget.selectedModel != widget.selectedModel) {
      _currentModel = widget.selectedModel;
      _loadMedicineInfo();
    }
  }

  void _loadMedicineInfo() {
    final repository = ref.read(prescriptionRepositoryProvider);
    setState(() {
      _medicineInfoFuture = repository.getMedicineInfoWithModel(
        widget.medicineName,
        patientAge: widget.patientAge,
        model: widget.selectedModel,
        forceRefresh: widget.forceRefresh,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    return FutureBuilder<dynamic>(
      future: _medicineInfoFuture,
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
                  'Error loading medicine information',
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
                  onPressed: _loadMedicineInfo,
                  child: const Text('Retry'),
                ),
              ],
            ),
          );
        }

        final medicineInfo = snapshot.data as Map<String, dynamic>;
        final originalDataLength = medicineInfo.toString().length;

        return Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            // Status badges
            Container(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  // Data size indicator
                  Container(
                    margin: const EdgeInsets.only(bottom: 8),
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                    decoration: BoxDecoration(
                      color: Colors.blue.shade100,
                      borderRadius: BorderRadius.circular(20),
                      border: Border.all(color: Colors.blue.shade300),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(Icons.data_usage, size: 16, color: Colors.blue.shade700),
                        const SizedBox(width: 6),
                        Text(
                          'Response Data: $originalDataLength characters',
                          style: TextStyle(
                            fontSize: 12,
                            color: Colors.blue.shade900,
                            fontWeight: FontWeight.w500,
                          ),
                        ),
                      ],
                    ),
                  ),
                  // Cache status indicator
                  if (medicineInfo['_cached'] == true)
                    Container(
                      margin: const EdgeInsets.only(bottom: 8),
                      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                      decoration: BoxDecoration(
                        color: Colors.orange.shade100,
                        borderRadius: BorderRadius.circular(20),
                        border: Border.all(color: Colors.orange.shade300),
                      ),
                      child: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Icon(Icons.cached, size: 16, color: Colors.orange.shade700),
                          const SizedBox(width: 6),
                          Text(
                            'From Cache • Tap refresh for fresh analysis',
                            style: TextStyle(
                              fontSize: 12,
                              color: Colors.orange.shade900,
                              fontWeight: FontWeight.w500,
                            ),
                          ),
                        ],
                      ),
                    ),
                  // Model info badge
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 6),
                    decoration: BoxDecoration(
                      color: Theme.of(context).primaryColor.withOpacity(0.1),
                      borderRadius: BorderRadius.circular(20),
                      border: Border.all(
                        color: Theme.of(context).primaryColor.withOpacity(0.3),
                      ),
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(
                          Icons.memory,
                          size: 16,
                          color: Theme.of(context).primaryColor,
                        ),
                        const SizedBox(width: 6),
                        Text(
                          'Powered by ${_getModelDisplayName(_currentModel)}',
                          style: TextStyle(
                            color: Theme.of(context).primaryColor,
                            fontSize: 12,
                            fontWeight: FontWeight.bold,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),

            // Header Card
            _buildHeaderCard(context, medicineInfo),

            // Tabs
            TabBar(
              controller: _tabController,
              labelColor: Theme.of(context).primaryColor,
              unselectedLabelColor: Colors.grey,
              indicatorColor: Theme.of(context).primaryColor,
              tabs: const [
                Tab(text: 'Dosage'),
                Tab(text: 'Side Effects'),
                Tab(text: 'Interactions'),
                Tab(text: 'Safety'),
              ],
            ),

            // Tab content
            Expanded(
              child: TabBarView(
                controller: _tabController,
                children: [
                  _buildDosageTab(context, medicineInfo),
                  _buildSideEffectsTab(context, medicineInfo),
                  _buildInteractionsTab(context, medicineInfo),
                  _buildSafetyTab(context, medicineInfo),
                ],
              ),
            ),
          ],
        );
      },
    );
  }

  Widget _buildHeaderCard(BuildContext context, Map<String, dynamic> medicineInfo) {
    return Card(
      margin: const EdgeInsets.symmetric(horizontal: 16),
      elevation: 2,
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              medicineInfo['genericName'] ?? widget.medicineName,
              style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                fontWeight: FontWeight.bold,
              ),
            ),
            if (medicineInfo['brandNames'] != null && medicineInfo['brandNames'] is List) ...[
              const SizedBox(height: 4),
              Text(
                'Brand Names: ${(medicineInfo['brandNames'] as List).join(', ')}',
                style: Theme.of(context).textTheme.titleSmall?.copyWith(
                  color: Colors.grey[700],
                ),
              ),
            ],
            if (medicineInfo['description'] != null) ...[
              const SizedBox(height: 12),
              Text(medicineInfo['description']),
            ],
            if (medicineInfo['therapeuticClass'] != null ||
                medicineInfo['pharmacologicalClass'] != null) ...[
              const SizedBox(height: 12),
              if (medicineInfo['therapeuticClass'] != null)
                _buildInfoChip(context, 'Therapeutic', medicineInfo['therapeuticClass']),
              if (medicineInfo['pharmacologicalClass'] != null)
                _buildInfoChip(context, 'Pharmacological', medicineInfo['pharmacologicalClass']),
            ],
            if (medicineInfo['mechanism'] != null) ...[
              const SizedBox(height: 12),
              const Text('Mechanism of Action:', style: TextStyle(fontWeight: FontWeight.bold)),
              const SizedBox(height: 4),
              Text(medicineInfo['mechanism']),
            ],
            if (medicineInfo['indications'] != null && medicineInfo['indications'] is List) ...[
              const SizedBox(height: 12),
              const Text('Indications:', style: TextStyle(fontWeight: FontWeight.bold)),
              const SizedBox(height: 4),
              ...(medicineInfo['indications'] as List).map((indication) => 
                Padding(
                  padding: const EdgeInsets.only(left: 8, bottom: 4),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('• '),
                      Expanded(child: Text(indication.toString())),
                    ],
                  ),
                ),
              ),
            ],
            if (medicineInfo['offlabelUses'] != null && medicineInfo['offlabelUses'] is List) ...[
              const SizedBox(height: 12),
              const Text('Off-Label Uses:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.orange)),
              const SizedBox(height: 4),
              ...(medicineInfo['offlabelUses'] as List).map((use) => 
                Padding(
                  padding: const EdgeInsets.only(left: 8, bottom: 4),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('• '),
                      Expanded(child: Text(use.toString())),
                    ],
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildInfoChip(BuildContext context, String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(top: 4),
      child: Wrap(
        spacing: 8,
        children: [
          Chip(
            label: Text('$label: $value', style: const TextStyle(fontSize: 12)),
            backgroundColor: Colors.blue.shade50,
            padding: EdgeInsets.zero,
            materialTapTargetSize: MaterialTapTargetSize.shrinkWrap,
          ),
        ],
      ),
    );
  }

  Widget _buildDosageTab(BuildContext context, Map<String, dynamic> medicineInfo) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (medicineInfo['dosage'] != null) ...[
            _buildDosageInfo(context, medicineInfo['dosage']),
          ] else ...[
            const Center(child: Text('No dosage information available')),
          ],
        ],
      ),
    );
  }

  Widget _buildSideEffectsTab(BuildContext context, Map<String, dynamic> medicineInfo) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (medicineInfo['sideEffects'] != null) ...[
            _buildSideEffects(context, medicineInfo['sideEffects']),
          ] else ...[
            const Center(child: Text('No side effects information available')),
          ],
          const SizedBox(height: 16),
          if (medicineInfo['contraindications'] != null) ...[
            _buildSectionHeader(context, 'Contraindications'),
            _buildListCard(context, medicineInfo['contraindications']),
          ],
          if (medicineInfo['blackBoxWarnings'] != null) ...[
            const SizedBox(height: 16),
            _buildSectionHeader(context, 'Black Box Warnings', Colors.red),
            _buildListCard(context, medicineInfo['blackBoxWarnings']),
          ],
        ],
      ),
    );
  }

  Widget _buildInteractionsTab(BuildContext context, Map<String, dynamic> medicineInfo) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (medicineInfo['drugInteractions'] != null) ...[
            _buildSectionHeader(context, 'Drug Interactions'),
            _buildDrugInteractions(context, medicineInfo['drugInteractions']),
          ] else ...[
            const Center(child: Text('No drug interactions information available')),
          ],
          if (medicineInfo['foodInteractions'] != null) ...[
            const SizedBox(height: 16),
            _buildSectionHeader(context, 'Food Interactions'),
            _buildListCard(context, medicineInfo['foodInteractions']),
          ],
        ],
      ),
    );
  }

  Widget _buildSafetyTab(BuildContext context, Map<String, dynamic> medicineInfo) {
    return SingleChildScrollView(
      padding: const EdgeInsets.all(16),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          if (medicineInfo['pregnancySafety'] != null) ...[
            _buildSectionHeader(context, 'Pregnancy Safety'),
            _buildSafetyCard(context, medicineInfo['pregnancySafety']),
            const SizedBox(height: 16),
          ],
          if (medicineInfo['lactationSafety'] != null) ...[
            _buildSectionHeader(context, 'Lactation Safety'),
            _buildSafetyCard(context, medicineInfo['lactationSafety']),
            const SizedBox(height: 16),
          ],
          if (medicineInfo['pediatricSafety'] != null) ...[
            _buildSectionHeader(context, 'Pediatric Safety'),
            _buildSafetyCard(context, medicineInfo['pediatricSafety']),
            const SizedBox(height: 16),
          ],
          if (medicineInfo['geriatricSafety'] != null) ...[
            _buildSectionHeader(context, 'Geriatric Safety'),
            _buildSafetyCard(context, medicineInfo['geriatricSafety']),
            const SizedBox(height: 16),
          ],
          if (medicineInfo['storage'] != null) ...[
            _buildSectionHeader(context, 'Storage'),
            _buildSafetyCard(context, medicineInfo['storage']),
          ],
          if (medicineInfo['overdose'] != null) ...[
            const SizedBox(height: 16),
            _buildSectionHeader(context, 'Overdose Information', Colors.red),
            _buildSafetyCard(context, medicineInfo['overdose']),
          ],
        ],
      ),
    );
  }

  Widget _buildSafetyCard(BuildContext context, dynamic safetyInfo) {
    if (safetyInfo is String) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Text(safetyInfo),
        ),
      );
    }
    if (safetyInfo is Map) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: safetyInfo.entries.map((entry) {
              return Padding(
                padding: const EdgeInsets.only(bottom: 8),
                child: _buildInfoRow(
                  entry.key.replaceAllMapped(
                    RegExp(r'([A-Z])'),
                    (match) => ' ${match.group(0)}',
                  ).trim(),
                  entry.value,
                ),
              );
            }).toList(),
          ),
        ),
      );
    }
    return const SizedBox.shrink();
  }

  String _getModelDisplayName(String modelKey) {
    switch (modelKey.toLowerCase()) {
      case 'haiku':
        return 'Claude Haiku';
      case 'sonnet':
        return 'Claude Sonnet';
      case 'opus':
        return 'Claude Opus';
      case 'gemini-flash':
        return 'Gemini Flash';
      case 'gemini-pro':
        return 'Gemini Pro';
      default:
        return modelKey;
    }
  }

  // Helper methods (reused from BasicMedicineInfoView)
  Widget _buildSectionHeader(BuildContext context, String title, [Color? color]) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Text(
        title,
        style: Theme.of(context).textTheme.titleLarge?.copyWith(
          fontWeight: FontWeight.bold,
          color: color,
        ),
      ),
    );
  }

  String _extractStringValue(dynamic value) {
    if (value is String) return value;
    if (value is Map) {
      return value['recommendation'] ?? value['safety'] ?? value['description'] ?? value.toString();
    }
    return value?.toString() ?? '';
  }

  Widget _buildDosageInfo(BuildContext context, dynamic dosage) {
    if (dosage is String) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Text(dosage),
        ),
      );
    }
    if (dosage is List) {
      return Column(
        children: (dosage as List).map((dose) {
          if (dose is Map) {
            return Card(
              margin: const EdgeInsets.only(bottom: 12),
              child: Padding(
                padding: const EdgeInsets.all(16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (dose['ageGroup'] != null)
                      Text(
                        dose['ageGroup'],
                        style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16),
                      ),
                    if (dose['indication'] != null)
                      _buildInfoRow('Indication', dose['indication']),
                    if (dose['route'] != null)
                      _buildInfoRow('Route', dose['route']),
                    if (dose['standardDose'] != null)
                      _buildInfoRow('Standard Dose', dose['standardDose']),
                    if (dose['frequency'] != null)
                      _buildInfoRow('Frequency', dose['frequency']),
                    if (dose['duration'] != null)
                      _buildInfoRow('Duration', dose['duration']),
                    if (dose['maxDailyDose'] != null)
                      _buildInfoRow('Max Daily Dose', dose['maxDailyDose']),
                    if (dose['renalAdjustment'] != null)
                      _buildInfoRow('Renal Adjustment', dose['renalAdjustment']),
                    if (dose['hepaticAdjustment'] != null)
                      _buildInfoRow('Hepatic Adjustment', dose['hepaticAdjustment']),
                  ],
                ),
              ),
            );
          }
          return const SizedBox.shrink();
        }).toList(),
      );
    }
    if (dosage is Map) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (dosage['standardDose'] != null)
                _buildInfoRow('Standard Dose', dosage['standardDose']),
              if (dosage['frequency'] != null)
                _buildInfoRow('Frequency', dosage['frequency']),
              if (dosage['duration'] != null)
                _buildInfoRow('Duration', dosage['duration']),
            ],
          ),
        ),
      );
    }
    return const SizedBox.shrink();
  }

  Widget _buildSideEffects(BuildContext context, dynamic sideEffects) {
    if (sideEffects is Map) {
      return Card(
        child: Padding(
          padding: const EdgeInsets.all(16),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              if (sideEffects['veryCommon'] != null && (sideEffects['veryCommon'] as List).isNotEmpty) ...[
                const Text('Very Common:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.orange)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['veryCommon']),
                const SizedBox(height: 12),
              ],
              if (sideEffects['common'] != null && (sideEffects['common'] as List).isNotEmpty) ...[
                const Text('Common:', style: TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['common']),
                const SizedBox(height: 12),
              ],
              if (sideEffects['uncommon'] != null && (sideEffects['uncommon'] as List).isNotEmpty) ...[
                const Text('Uncommon:', style: TextStyle(fontWeight: FontWeight.bold)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['uncommon']),
                const SizedBox(height: 12),
              ],
              if (sideEffects['rare'] != null && (sideEffects['rare'] as List).isNotEmpty) ...[
                const Text('Rare:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.deepOrange)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['rare']),
                const SizedBox(height: 12),
              ],
              if (sideEffects['lifeThreatening'] != null && (sideEffects['lifeThreatening'] as List).isNotEmpty) ...[
                const Text('Life-Threatening:', style: TextStyle(fontWeight: FontWeight.bold, color: Colors.red)),
                const SizedBox(height: 8),
                ..._buildListItems(sideEffects['lifeThreatening']),
              ],
            ],
          ),
        ),
      );
    }
    return _buildListCard(context, sideEffects);
  }

  Widget _buildWarnings(BuildContext context, dynamic warnings) {
    return Card(
      color: Colors.red[50],
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: _buildListItems(warnings, icon: Icons.warning, color: Colors.red[900]),
        ),
      ),
    );
  }

  Widget _buildDrugInteractions(BuildContext context, dynamic interactions) {
    if (interactions is! List) return const SizedBox.shrink();
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: (interactions as List).map((interaction) {
            if (interaction is Map) {
              return Padding(
                padding: const EdgeInsets.only(bottom: 16),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      interaction['drug'] ?? '',
                      style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 15),
                    ),
                    const SizedBox(height: 4),
                    if (interaction['severity'] != null)
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                        decoration: BoxDecoration(
                          color: _getSeverityColor(interaction['severity']),
                          borderRadius: BorderRadius.circular(4),
                        ),
                        child: Text(
                          'Severity: ${interaction['severity']}',
                          style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.bold),
                        ),
                      ),
                    if (interaction['effect'] != null) ...[
                      const SizedBox(height: 4),
                      Text('Effect: ${interaction['effect']}'),
                    ],
                    if (interaction['management'] != null) ...[
                      const SizedBox(height: 4),
                      Text(
                        'Management: ${interaction['management']}',
                        style: const TextStyle(fontStyle: FontStyle.italic),
                      ),
                    ],
                    const Divider(height: 20),
                  ],
                ),
              );
            }
            return Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: Row(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text('• '),
                  Expanded(child: Text(interaction.toString())),
                ],
              ),
            );
          }).toList(),
        ),
      ),
    );
  }

  Color _getSeverityColor(String severity) {
    switch (severity.toLowerCase()) {
      case 'major':
      case 'severe':
        return Colors.red;
      case 'moderate':
        return Colors.orange;
      case 'minor':
        return Colors.amber;
      default:
        return Colors.grey;
    }
  }

  Widget _buildListCard(BuildContext context, dynamic items) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: _buildListItems(items),
        ),
      ),
    );
  }

  List<Widget> _buildListItems(dynamic items, {IconData? icon, Color? color}) {
    if (items is! List) return [];
    if ((items as List).isEmpty) return [const Text('None', style: TextStyle(fontStyle: FontStyle.italic))];
    return items.map((item) {
      return Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: Row(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (icon != null) ...[
              Icon(icon, size: 20, color: color),
              const SizedBox(width: 8),
            ] else
              const Text('• '),
            Expanded(
              child: Text(
                item.toString(),
                style: color != null ? TextStyle(color: color, fontWeight: FontWeight.w500) : null,
              ),
            ),
          ],
        ),
      );
    }).toList();
  }

  Widget _buildInfoRow(String label, dynamic value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(
            '$label: ',
            style: const TextStyle(fontWeight: FontWeight.bold),
          ),
          Expanded(child: Text(_extractStringValue(value))),
        ],
      ),
    );
  }
}
