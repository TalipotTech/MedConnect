import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/enhanced_medicine_models.dart';
import '../../data/repositories/prescription_repository.dart';

class EnhancedMedicineDetailScreen extends ConsumerStatefulWidget {
  final String medicineName;
  final int? patientAge;

  const EnhancedMedicineDetailScreen({
    super.key,
    required this.medicineName,
    this.patientAge,
  });

  @override
  ConsumerState<EnhancedMedicineDetailScreen> createState() =>
      _EnhancedMedicineDetailScreenState();
}

class _EnhancedMedicineDetailScreenState
    extends ConsumerState<EnhancedMedicineDetailScreen> {
  late Future<EnhancedMedicineInfo> _medicineInfoFuture;

  @override
  void initState() {
    super.initState();
    _loadMedicineInfo();
  }

  void _loadMedicineInfo() {
    final repository = ref.read(prescriptionRepositoryProvider);
    setState(() {
      _medicineInfoFuture = repository.getEnhancedMedicineInfo(
        widget.medicineName,
        patientAge: widget.patientAge,
      );
    });
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(widget.medicineName),
        backgroundColor: Theme.of(context).colorScheme.primary,
        foregroundColor: Colors.white,
      ),
      body: FutureBuilder<EnhancedMedicineInfo>(
        future: _medicineInfoFuture,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }

          if (snapshot.hasError) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(16.0),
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
              ),
            );
          }

          final medicine = snapshot.data!;

          return SingleChildScrollView(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                // Header Card
                _buildHeaderCard(context, medicine),

                // Tabs for different sections
                _buildTabView(context, medicine),
              ],
            ),
          );
        },
      ),
    );
  }

  Widget _buildHeaderCard(BuildContext context, EnhancedMedicineInfo medicine) {
    return Card(
      margin: const EdgeInsets.all(16),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              medicine.name,
              style: Theme.of(context).textTheme.headlineSmall?.copyWith(
                    fontWeight: FontWeight.bold,
                  ),
            ),
            if (medicine.genericName != null) ...[
              const SizedBox(height: 4),
              Text(
                'Generic: ${medicine.genericName}',
                style: Theme.of(context).textTheme.titleMedium?.copyWith(
                      color: Colors.grey[700],
                    ),
              ),
            ],
            if (medicine.drugClass != null) ...[
              const SizedBox(height: 8),
              Wrap(
                spacing: 8,
                children: [
                  Chip(
                    label: Text(medicine.drugClass!),
                    backgroundColor: Colors.blue[100],
                  ),
                  if (medicine.drugSubclass != null)
                    Chip(
                      label: Text(medicine.drugSubclass!),
                      backgroundColor: Colors.blue[50],
                    ),
                ],
              ),
            ],
            if (medicine.mechanismOfAction != null) ...[
              const SizedBox(height: 12),
              Text(
                'Mechanism of Action',
                style: Theme.of(context).textTheme.titleSmall?.copyWith(
                      fontWeight: FontWeight.bold,
                    ),
              ),
              const SizedBox(height: 4),
              Text(medicine.mechanismOfAction!),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildTabView(BuildContext context, EnhancedMedicineInfo medicine) {
    return DefaultTabController(
      length: 8,
      child: Column(
        children: [
          TabBar(
            isScrollable: true,
            labelColor: Theme.of(context).primaryColor,
            unselectedLabelColor: Colors.grey,
            tabs: const [
              Tab(text: 'Overview'),
              Tab(text: 'Dosage'),
              Tab(text: 'Brands'),
              Tab(text: 'Side Effects'),
              Tab(text: 'Interactions'),
              Tab(text: 'Safety'),
              Tab(text: 'Storage'),
              Tab(text: 'Pharmacology'),
            ],
          ),
          SizedBox(
            height: MediaQuery.of(context).size.height - 350,
            child: TabBarView(
              children: [
                _buildOverviewTab(context, medicine),
                _buildDosageTab(context, medicine),
                _buildBrandsTab(context, medicine),
                _buildSideEffectsTab(context, medicine),
                _buildInteractionsTab(context, medicine),
                _buildSafetyTab(context, medicine),
                _buildStorageTab(context, medicine),
                _buildPharmacologyTab(context, medicine),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _buildOverviewTab(BuildContext context, EnhancedMedicineInfo medicine) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (medicine.approvedUses != null && medicine.approvedUses!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Approved Uses', Icons.check_circle),
          _buildBulletList(medicine.approvedUses!),
          const SizedBox(height: 16),
        ],
        if (medicine.offLabelUses != null && medicine.offLabelUses!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Off-Label Uses', Icons.info_outline),
          _buildBulletList(medicine.offLabelUses!),
          const SizedBox(height: 16),
        ],
        if (medicine.contraindications != null && medicine.contraindications!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Contraindications', Icons.warning, Colors.red),
          _buildBulletList(medicine.contraindications!, isWarning: true),
          const SizedBox(height: 16),
        ],
        if (medicine.blackBoxWarnings != null && medicine.blackBoxWarnings!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Black Box Warnings', Icons.dangerous, Colors.red),
          ...medicine.blackBoxWarnings!.map((warning) => Card(
                color: Colors.red[50],
                child: Padding(
                  padding: const EdgeInsets.all(12),
                  child: Text(
                    warning,
                    style: TextStyle(
                      color: Colors.red[900],
                      fontWeight: FontWeight.w500,
                    ),
                  ),
                ),
              )),
          const SizedBox(height: 16),
        ],
        if (medicine.formulations != null && medicine.formulations!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Available Formulations', Icons.medication),
          ...medicine.formulations!.map((f) => ListTile(
                leading: const Icon(Icons.medical_services),
                title: Text(f.type),
                subtitle: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    if (f.description != null) Text(f.description!),
                    if (f.strengths != null && f.strengths!.isNotEmpty)
                      Text('Strengths: ${f.strengths!.join(", ")}'),
                    if (f.route != null) Text('Route: ${f.route}'),
                  ],
                ),
              )),
        ],
      ],
    );
  }

  Widget _buildDosageTab(BuildContext context, EnhancedMedicineInfo medicine) {
    final dosageByAge = medicine.dosageByAge;
    if (dosageByAge == null) {
      return const Center(child: Text('No dosage information available'));
    }

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (dosageByAge.neonate != null)
          _buildDosageCard(context, 'Neonate (0-1 month)', dosageByAge.neonate!, Icons.baby_changing_station),
        if (dosageByAge.infant != null)
          _buildDosageCard(context, 'Infant (1-24 months)', dosageByAge.infant!, Icons.child_care),
        if (dosageByAge.child != null)
          _buildDosageCard(context, 'Child (2-12 years)', dosageByAge.child!, Icons.child_friendly),
        if (dosageByAge.adolescent != null)
          _buildDosageCard(context, 'Adolescent (12-18 years)', dosageByAge.adolescent!, Icons.person),
        if (dosageByAge.adult != null)
          _buildDosageCard(context, 'Adult (18-65 years)', dosageByAge.adult!, Icons.person_outline),
        if (dosageByAge.elderly != null)
          _buildDosageCard(context, 'Elderly (>65 years)', dosageByAge.elderly!, Icons.elderly),
        if (dosageByAge.pregnant != null)
          _buildDosageCard(context, 'Pregnant', dosageByAge.pregnant!, Icons.pregnant_woman, Colors.pink),
        if (dosageByAge.breastfeeding != null)
          _buildDosageCard(context, 'Breastfeeding', dosageByAge.breastfeeding!, Icons.child_care, Colors.purple),

        // Renal and Hepatic Dosing
        if (medicine.renalDosing != null) ...[
          const SizedBox(height: 16),
          _buildSectionHeader(context, 'Renal Dosing Adjustments', Icons.water_drop),
          _buildRenalDosingCard(context, medicine.renalDosing!),
        ],
        if (medicine.hepaticDosing != null) ...[
          const SizedBox(height: 16),
          _buildSectionHeader(context, 'Hepatic Dosing Adjustments', Icons.health_and_safety),
          _buildHepaticDosingCard(context, medicine.hepaticDosing!),
        ],
      ],
    );
  }

  Widget _buildDosageCard(BuildContext context, String ageGroup, DosageInfo dosage, IconData icon, [Color? color]) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Icon(icon, color: color ?? Theme.of(context).primaryColor),
                const SizedBox(width: 8),
                Text(
                  ageGroup,
                  style: Theme.of(context).textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.bold,
                        color: color,
                      ),
                ),
              ],
            ),
            const Divider(),
            if (dosage.standardDose != null) _buildInfoRow('Standard Dose', dosage.standardDose!),
            if (dosage.maximumDose != null) _buildInfoRow('Maximum Dose', dosage.maximumDose!),
            if (dosage.frequency != null) _buildInfoRow('Frequency', dosage.frequency!),
            if (dosage.duration != null) _buildInfoRow('Duration', dosage.duration!),
            if (dosage.specialInstructions != null) ...[
              const SizedBox(height: 8),
              Container(
                padding: const EdgeInsets.all(8),
                decoration: BoxDecoration(
                  color: Colors.blue[50],
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Icon(Icons.info_outline, size: 20, color: Colors.blue),
                    const SizedBox(width: 8),
                    Expanded(
                      child: Text(
                        dosage.specialInstructions!,
                        style: const TextStyle(fontSize: 13),
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildBrandsTab(BuildContext context, EnhancedMedicineInfo medicine) {
    final brands = medicine.brands;
    if (brands == null || brands.isEmpty) {
      return const Center(child: Text('No brand information available'));
    }

    // Group brands by category
    final premiumBrands = brands.where((b) => b.category == 'Premium').toList();
    final popularBrands = brands.where((b) => b.category == 'Popular').toList();
    final economyBrands = brands.where((b) => b.category == 'Economy').toList();
    final janAushadhiBrands = brands.where((b) => b.isJanAushadhi).toList();

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (premiumBrands.isNotEmpty) ...[
          _buildSectionHeader(context, 'Premium Brands', Icons.star, Colors.amber),
          ...premiumBrands.map((b) => _buildBrandCard(context, b)),
          const SizedBox(height: 16),
        ],
        if (popularBrands.isNotEmpty) ...[
          _buildSectionHeader(context, 'Popular Brands', Icons.trending_up, Colors.blue),
          ...popularBrands.map((b) => _buildBrandCard(context, b)),
          const SizedBox(height: 16),
        ],
        if (economyBrands.isNotEmpty) ...[
          _buildSectionHeader(context, 'Economy Brands', Icons.attach_money, Colors.green),
          ...economyBrands.map((b) => _buildBrandCard(context, b)),
          const SizedBox(height: 16),
        ],
        if (janAushadhiBrands.isNotEmpty) ...[
          _buildSectionHeader(context, 'Jan Aushadhi', Icons.medication, Colors.orange),
          ...janAushadhiBrands.map((b) => _buildBrandCard(context, b)),
        ],
      ],
    );
  }

  Widget _buildBrandCard(BuildContext context, BrandInfo brand) {
    return Card(
      margin: const EdgeInsets.only(bottom: 12),
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Row(
              children: [
                Expanded(
                  child: Text(
                    brand.name,
                    style: Theme.of(context).textTheme.titleMedium?.copyWith(
                          fontWeight: FontWeight.bold,
                        ),
                  ),
                ),
                if (brand.marketRank != null)
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: Colors.amber[100],
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: Text(
                      '#${brand.marketRank}',
                      style: TextStyle(
                        fontWeight: FontWeight.bold,
                        color: Colors.amber[900],
                      ),
                    ),
                  ),
              ],
            ),
            if (brand.company != null) ...[
              const SizedBox(height: 4),
              Text(
                brand.company!.name,
                style: TextStyle(
                  color: Colors.grey[600],
                  fontWeight: FontWeight.w500,
                ),
              ),
            ],
            const Divider(),
            if (brand.priceRange != null)
              _buildInfoRow('Price Range', brand.priceRange!),
            if (brand.mrpMin != null && brand.mrpMax != null)
              _buildInfoRow('MRP', '₹${brand.mrpMin} - ₹${brand.mrpMax}'),
            if (brand.pharmacyMargin != null)
              _buildInfoRow('Pharmacy Margin', brand.pharmacyMargin!),
            if (brand.requiresPrescription)
              Chip(
                label: const Text('Prescription Required'),
                backgroundColor: Colors.orange[100],
                avatar: const Icon(Icons.receipt, size: 16),
              ),
            if (brand.specialFeatures != null && brand.specialFeatures!.isNotEmpty) ...[
              const SizedBox(height: 8),
              Wrap(
                spacing: 4,
                runSpacing: 4,
                children: brand.specialFeatures!
                    .map((f) => Chip(
                          label: Text(f, style: const TextStyle(fontSize: 12)),
                          backgroundColor: Colors.blue[50],
                        ))
                    .toList(),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildSideEffectsTab(BuildContext context, EnhancedMedicineInfo medicine) {
    final sideEffects = medicine.sideEffects;
    if (sideEffects == null) {
      return const Center(child: Text('No side effect information available'));
    }

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (sideEffects.lifeThreatening != null && sideEffects.lifeThreatening!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Life-Threatening', Icons.warning, Colors.red),
          _buildBulletList(sideEffects.lifeThreatening!, isWarning: true),
          const SizedBox(height: 16),
        ],
        if (sideEffects.veryCommon != null && sideEffects.veryCommon!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Very Common (>10%)', Icons.people),
          _buildBulletList(sideEffects.veryCommon!),
          const SizedBox(height: 16),
        ],
        if (sideEffects.common != null && sideEffects.common!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Common (1-10%)', Icons.person),
          _buildBulletList(sideEffects.common!),
          const SizedBox(height: 16),
        ],
        if (sideEffects.uncommon != null && sideEffects.uncommon!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Uncommon (0.1-1%)', Icons.person_outline),
          _buildBulletList(sideEffects.uncommon!),
          const SizedBox(height: 16),
        ],
        if (sideEffects.rare != null && sideEffects.rare!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Rare (<0.1%)', Icons.star_border),
          _buildBulletList(sideEffects.rare!),
        ],
      ],
    );
  }

  Widget _buildInteractionsTab(BuildContext context, EnhancedMedicineInfo medicine) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (medicine.drugInteractions != null && medicine.drugInteractions!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Drug Interactions', Icons.medical_services),
          ...medicine.drugInteractions!.map((interaction) => Card(
                margin: const EdgeInsets.only(bottom: 12),
                child: ListTile(
                  leading: Icon(
                    Icons.warning,
                    color: _getSeverityColor(interaction.severity),
                  ),
                  title: Text(interaction.drug),
                  subtitle: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(
                        'Severity: ${interaction.severity}',
                        style: TextStyle(
                          color: _getSeverityColor(interaction.severity),
                          fontWeight: FontWeight.bold,
                        ),
                      ),
                      if (interaction.effect != null) Text('Effect: ${interaction.effect}'),
                      if (interaction.management != null) Text('Management: ${interaction.management}'),
                    ],
                  ),
                ),
              )),
          const SizedBox(height: 16),
        ],
        if (medicine.foodInteractions != null && medicine.foodInteractions!.isNotEmpty) ...[
          _buildSectionHeader(context, 'Food Interactions', Icons.restaurant),
          _buildBulletList(medicine.foodInteractions!),
        ],
      ],
    );
  }

  Widget _buildSafetyTab(BuildContext context, EnhancedMedicineInfo medicine) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (medicine.pregnancySafety != null) ...[
          _buildSectionHeader(context, 'Pregnancy Safety', Icons.pregnant_woman, Colors.pink),
          _buildPregnancySafetyCard(context, medicine.pregnancySafety!),
          const SizedBox(height: 16),
        ],
        if (medicine.lactationSafety != null) ...[
          _buildSectionHeader(context, 'Lactation Safety', Icons.child_care, Colors.purple),
          _buildLactationSafetyCard(context, medicine.lactationSafety!),
          const SizedBox(height: 16),
        ],
        if (medicine.pediatricSafety != null) ...[
          _buildSectionHeader(context, 'Pediatric Safety', Icons.child_friendly, Colors.blue),
          _buildPediatricSafetyCard(context, medicine.pediatricSafety!),
          const SizedBox(height: 16),
        ],
        if (medicine.geriatricSafety != null) ...[
          _buildSectionHeader(context, 'Geriatric Safety', Icons.elderly, Colors.orange),
          _buildGeriatricSafetyCard(context, medicine.geriatricSafety!),
        ],
      ],
    );
  }

  Widget _buildStorageTab(BuildContext context, EnhancedMedicineInfo medicine) {
    final storage = medicine.storage;
    final overdose = medicine.overdose;

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (storage != null) ...[
          _buildSectionHeader(context, 'Storage Information', Icons.storage),
          Card(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  if (storage.temperature != null) _buildInfoRow('Temperature', storage.temperature!),
                  if (storage.lightSensitivity != null) _buildInfoRow('Light', storage.lightSensitivity!),
                  if (storage.humidity != null) _buildInfoRow('Humidity', storage.humidity!),
                  if (storage.shelfLife != null) _buildInfoRow('Shelf Life', storage.shelfLife!),
                  if (storage.specialInstructions != null) ...[
                    const Divider(),
                    Text(
                      storage.specialInstructions!,
                      style: const TextStyle(fontWeight: FontWeight.w500),
                    ),
                  ],
                ],
              ),
            ),
          ),
          const SizedBox(height: 16),
        ],
        if (overdose != null) ...[
          _buildSectionHeader(context, 'Overdose Information', Icons.warning, Colors.red),
          Card(
            color: Colors.red[50],
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  if (overdose.toxicDose != null) _buildInfoRow('Toxic Dose', overdose.toxicDose!),
                  if (overdose.symptoms != null && overdose.symptoms!.isNotEmpty) ...[
                    const SizedBox(height: 8),
                    const Text(
                      'Symptoms:',
                      style: TextStyle(fontWeight: FontWeight.bold),
                    ),
                    ...overdose.symptoms!.map((s) => Padding(
                          padding: const EdgeInsets.only(left: 16, top: 4),
                          child: Text('• $s'),
                        )),
                  ],
                  if (overdose.antidote != null) ...[
                    const Divider(),
                    _buildInfoRow('Antidote', overdose.antidote!),
                  ],
                  if (overdose.management != null) ...[
                    const SizedBox(height: 8),
                    Text(
                      overdose.management!,
                      style: const TextStyle(fontWeight: FontWeight.w500),
                    ),
                  ],
                ],
              ),
            ),
          ),
        ],
      ],
    );
  }

  Widget _buildPharmacologyTab(BuildContext context, EnhancedMedicineInfo medicine) {
    final pharmacokinetics = medicine.pharmacokinetics;
    if (pharmacokinetics == null) {
      return const Center(child: Text('No pharmacology information available'));
    }

    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        _buildSectionHeader(context, 'Pharmacokinetics', Icons.science),
        Card(
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                if (pharmacokinetics.absorption != null)
                  _buildPharmacologySection('Absorption', pharmacokinetics.absorption!),
                if (pharmacokinetics.distribution != null)
                  _buildPharmacologySection('Distribution', pharmacokinetics.distribution!),
                if (pharmacokinetics.metabolism != null)
                  _buildPharmacologySection('Metabolism', pharmacokinetics.metabolism!),
                if (pharmacokinetics.excretion != null)
                  _buildPharmacologySection('Excretion', pharmacokinetics.excretion!),
                if (pharmacokinetics.halfLife != null)
                  _buildPharmacologySection('Half-Life', pharmacokinetics.halfLife!),
                if (pharmacokinetics.bioavailability != null)
                  _buildPharmacologySection('Bioavailability', pharmacokinetics.bioavailability!),
              ],
            ),
          ),
        ),
      ],
    );
  }

  // Helper Widgets

  Widget _buildSectionHeader(BuildContext context, String title, IconData icon, [Color? color]) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 12),
      child: Row(
        children: [
          Icon(icon, color: color ?? Theme.of(context).primaryColor),
          const SizedBox(width: 8),
          Text(
            title,
            style: Theme.of(context).textTheme.titleLarge?.copyWith(
                  fontWeight: FontWeight.bold,
                  color: color,
                ),
          ),
        ],
      ),
    );
  }

  Widget _buildBulletList(List<String> items, {bool isWarning = false}) {
    return Card(
      color: isWarning ? Colors.red[50] : null,
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: items
              .map((item) => Padding(
                    padding: const EdgeInsets.only(bottom: 8),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          '• ',
                          style: TextStyle(
                            fontSize: 16,
                            color: isWarning ? Colors.red[900] : null,
                          ),
                        ),
                        Expanded(
                          child: Text(
                            item,
                            style: TextStyle(
                              color: isWarning ? Colors.red[900] : null,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ))
              .toList(),
        ),
      ),
    );
  }

  Widget _buildInfoRow(String label, String value) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          SizedBox(
            width: 120,
            child: Text(
              label,
              style: const TextStyle(
                fontWeight: FontWeight.w600,
                color: Colors.grey,
              ),
            ),
          ),
          Expanded(
            child: Text(value),
          ),
        ],
      ),
    );
  }

  Widget _buildRenalDosingCard(BuildContext context, RenalDosingInfo renal) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (renal.mildImpairment != null)
              _buildInfoRow('Mild (CrCl 50-80)', renal.mildImpairment!),
            if (renal.moderateImpairment != null)
              _buildInfoRow('Moderate (CrCl 10-50)', renal.moderateImpairment!),
            if (renal.severeImpairment != null)
              _buildInfoRow('Severe (CrCl <10)', renal.severeImpairment!),
            if (renal.dialysis != null)
              _buildInfoRow('Dialysis', renal.dialysis!),
          ],
        ),
      ),
    );
  }

  Widget _buildHepaticDosingCard(BuildContext context, HepaticDosingInfo hepatic) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (hepatic.mildImpairment != null)
              _buildInfoRow('Mild Impairment', hepatic.mildImpairment!),
            if (hepatic.moderateImpairment != null)
              _buildInfoRow('Moderate Impairment', hepatic.moderateImpairment!),
            if (hepatic.severeImpairment != null)
              _buildInfoRow('Severe Impairment', hepatic.severeImpairment!),
          ],
        ),
      ),
    );
  }

  Widget _buildPregnancySafetyCard(BuildContext context, PregnancyInfo pregnancy) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (pregnancy.category != null)
              _buildInfoRow('Category', pregnancy.category!),
            if (pregnancy.firstTrimester != null)
              _buildInfoRow('1st Trimester', pregnancy.firstTrimester!),
            if (pregnancy.secondTrimester != null)
              _buildInfoRow('2nd Trimester', pregnancy.secondTrimester!),
            if (pregnancy.thirdTrimester != null)
              _buildInfoRow('3rd Trimester', pregnancy.thirdTrimester!),
            if (pregnancy.recommendation != null) ...[
              const Divider(),
              Text(
                pregnancy.recommendation!,
                style: const TextStyle(fontWeight: FontWeight.w500),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildLactationSafetyCard(BuildContext context, LactationInfo lactation) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (lactation.safety != null)
              _buildInfoRow('Safety', lactation.safety!),
            if (lactation.excretionInMilk != null)
              _buildInfoRow('Excretion in Milk', lactation.excretionInMilk!),
            if (lactation.recommendation != null) ...[
              const Divider(),
              Text(
                lactation.recommendation!,
                style: const TextStyle(fontWeight: FontWeight.w500),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildPediatricSafetyCard(BuildContext context, PediatricInfo pediatric) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (pediatric.minimumAge != null)
              _buildInfoRow('Minimum Age', pediatric.minimumAge!),
            if (pediatric.safetyProfile != null)
              _buildInfoRow('Safety Profile', pediatric.safetyProfile!),
            if (pediatric.specialConsiderations != null) ...[
              const Divider(),
              Text(
                pediatric.specialConsiderations!,
                style: const TextStyle(fontWeight: FontWeight.w500),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildGeriatricSafetyCard(BuildContext context, GeriatricInfo geriatric) {
    return Card(
      child: Padding(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            if (geriatric.safetyProfile != null)
              _buildInfoRow('Safety Profile', geriatric.safetyProfile!),
            if (geriatric.doseAdjustment != null)
              _buildInfoRow('Dose Adjustment', geriatric.doseAdjustment!),
            if (geriatric.precautions != null) ...[
              const Divider(),
              Text(
                geriatric.precautions!,
                style: const TextStyle(fontWeight: FontWeight.w500),
              ),
            ],
          ],
        ),
      ),
    );
  }

  Widget _buildPharmacologySection(String title, String content) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(
          title,
          style: const TextStyle(
            fontWeight: FontWeight.bold,
            fontSize: 16,
          ),
        ),
        const SizedBox(height: 4),
        Text(content),
        const Divider(),
      ],
    );
  }

  Color _getSeverityColor(String severity) {
    switch (severity.toLowerCase()) {
      case 'major':
        return Colors.red;
      case 'moderate':
        return Colors.orange;
      case 'minor':
        return Colors.yellow[700]!;
      default:
        return Colors.grey;
    }
  }
}
