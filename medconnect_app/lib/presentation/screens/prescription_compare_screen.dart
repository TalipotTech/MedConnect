import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import '../../data/models/prescription_models.dart';
import '../../data/repositories/prescription_repository.dart';
import '../widgets/scan_quality.dart';

/// Side-by-side comparison of two scans of the same prescription. Values that differ are
/// highlighted (amber, with a ≠ marker); medicines, diagnoses and lab tests read by only one
/// scan are flagged. The earlier scan is always on the left.
class PrescriptionCompareScreen extends ConsumerStatefulWidget {
  final String firstId;
  final String secondId;

  const PrescriptionCompareScreen({super.key, required this.firstId, required this.secondId});

  @override
  ConsumerState<PrescriptionCompareScreen> createState() => _PrescriptionCompareScreenState();
}

class _PrescriptionCompareScreenState extends ConsumerState<PrescriptionCompareScreen> {
  late Future<List<PrescriptionDetailResponse>> _future;
  bool _onlyDifferences = false;

  static final Color _diffColor = Colors.amber.shade100;
  static final Color _diffBorder = Colors.amber.shade700;

  @override
  void initState() {
    super.initState();
    final repository = ref.read(prescriptionRepositoryProvider);
    _future = Future.wait([
      repository.getPrescriptionByMongoId(widget.firstId),
      repository.getPrescriptionByMongoId(widget.secondId),
    ]).then((scans) {
      // Earlier scan on the left.
      scans.sort((a, b) => _parseTime(a.createdAt).compareTo(_parseTime(b.createdAt)));
      return scans;
    });
  }

  static DateTime _parseTime(String value) =>
      DateTime.tryParse(value)?.toLocal() ?? DateTime.fromMillisecondsSinceEpoch(0);

  static String _formatTime(String value) {
    final t = _parseTime(value);
    final hour = t.hour % 12 == 0 ? 12 : t.hour % 12;
    return '${t.day}/${t.month} $hour:${t.minute.toString().padLeft(2, '0')} ${t.hour < 12 ? 'AM' : 'PM'}';
  }

  /// Case, spacing and punctuation are not differences ("Lipid Profile" == "lipid profile").
  static String _norm(String? value) => (value ?? '')
      .toLowerCase()
      .replaceAll(RegExp(r'[^a-z0-9/+\-]+'), ' ')
      .trim()
      .replaceAll(RegExp(r'\s+'), ' ');

  static bool _same(String? a, String? b) => _norm(a) == _norm(b);

  static String _show(String? value) => (value == null || value.trim().isEmpty) ? '—' : value.trim();

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Compare scans')),
      body: FutureBuilder<List<PrescriptionDetailResponse>>(
        future: _future,
        builder: (context, snapshot) {
          if (snapshot.connectionState != ConnectionState.done) {
            return const Center(child: CircularProgressIndicator());
          }
          if (snapshot.hasError || snapshot.data == null || snapshot.data!.length != 2) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Text('Could not load both scans.\n${snapshot.error ?? ''}',
                    textAlign: TextAlign.center),
              ),
            );
          }
          final a = snapshot.data![0];
          final b = snapshot.data![1];
          final sections = _buildSections(a, b);
          final diffCount = sections.fold<int>(0, (sum, s) => sum + s.diffCount);

          return ListView(
            padding: const EdgeInsets.all(12),
            children: [
              _buildHeader(a, b),
              const SizedBox(height: 12),
              _buildSummary(diffCount),
              SwitchListTile(
                contentPadding: EdgeInsets.zero,
                dense: true,
                title: const Text('Only show differences'),
                value: _onlyDifferences,
                onChanged: (v) => setState(() => _onlyDifferences = v),
              ),
              for (final section in sections)
                if (!_onlyDifferences || section.diffCount > 0) _buildSection(section),
              const SizedBox(height: 24),
            ],
          );
        },
      ),
    );
  }

  // ---------------------------------------------------------------------------
  // Header and summary
  // ---------------------------------------------------------------------------

  Widget _buildHeader(PrescriptionDetailResponse a, PrescriptionDetailResponse b) {
    Widget card(String title, PrescriptionDetailResponse p) {
      final details = p.medicines.length +
          (p.ocrData.diagnosisList?.length ?? 0) +
          (p.ocrData.labTestsRequested?.length ?? 0);
      return Expanded(
        child: Card(
          margin: EdgeInsets.zero,
          child: Padding(
            padding: const EdgeInsets.all(10),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: const TextStyle(fontWeight: FontWeight.bold)),
                Text(_formatTime(p.createdAt), style: TextStyle(fontSize: 12, color: Colors.grey[700])),
                const SizedBox(height: 6),
                ScanQualityBadge(p.ocrData.ocrQuality),
                const SizedBox(height: 4),
                ScanInfoChip('$details details', icon: Icons.checklist),
              ],
            ),
          ),
        ),
      );
    }

    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        card('Earlier scan', a),
        const SizedBox(width: 8),
        card('Later scan', b),
      ],
    );
  }

  Widget _buildSummary(int diffCount) {
    final same = diffCount == 0;
    return Container(
      padding: const EdgeInsets.all(10),
      decoration: BoxDecoration(
        color: same ? Colors.green.shade50 : _diffColor,
        borderRadius: BorderRadius.circular(8),
        border: Border.all(color: same ? Colors.green.shade300 : _diffBorder),
      ),
      child: Row(
        children: [
          Icon(same ? Icons.check_circle : Icons.difference,
              color: same ? Colors.green.shade700 : Colors.amber.shade900),
          const SizedBox(width: 8),
          Expanded(
            child: Text(
              same
                  ? 'Both scans read the same details.'
                  : '$diffCount difference${diffCount == 1 ? '' : 's'} found. Differences are highlighted below.',
              style: const TextStyle(fontWeight: FontWeight.w600),
            ),
          ),
        ],
      ),
    );
  }

  // ---------------------------------------------------------------------------
  // Building the comparison
  // ---------------------------------------------------------------------------

  List<_Section> _buildSections(PrescriptionDetailResponse a, PrescriptionDetailResponse b) {
    final oa = a.ocrData, ob = b.ocrData;
    final sections = <_Section>[
      _Section('Patient', Icons.person, [
        _FieldRow('Name', oa.patientInfo?.name ?? oa.patientName, ob.patientInfo?.name ?? ob.patientName),
        _FieldRow('Age', oa.patientInfo?.age ?? oa.patientAge, ob.patientInfo?.age ?? ob.patientAge),
        _FieldRow('Gender', oa.patientInfo?.gender ?? oa.patientGender, ob.patientInfo?.gender ?? ob.patientGender),
        _FieldRow('Visit date', oa.patientInfo?.dateOfVisit ?? oa.prescriptionDate,
            ob.patientInfo?.dateOfVisit ?? ob.prescriptionDate),
      ]),
      _Section('Doctor', Icons.medical_services, [
        _FieldRow('Doctor', oa.doctorInfo?.name ?? oa.doctorName, ob.doctorInfo?.name ?? ob.doctorName),
        _FieldRow('Hospital', oa.doctorInfo?.hospitalName ?? oa.hospitalName,
            ob.doctorInfo?.hospitalName ?? ob.hospitalName),
      ]),
    ];

    // Vitals only reach roles allowed to see them; skip the section when neither scan has any.
    final va = oa.vitals, vb = ob.vitals;
    if ((va?.entries.isNotEmpty ?? false) || (vb?.entries.isNotEmpty ?? false)) {
      sections.add(_Section('Vitals', Icons.monitor_heart, [
        _FieldRow('BP', va?.bloodPressure, vb?.bloodPressure),
        _FieldRow('Pulse', va?.pulse, vb?.pulse),
        _FieldRow('Temperature', va?.temperature, vb?.temperature),
        _FieldRow('Weight', va?.weight, vb?.weight),
        _FieldRow('SpO2', va?.spo2, vb?.spo2),
      ].where((r) => r.a != null || r.b != null).toList()));
    }

    sections.add(_Section.list('Diagnosis', Icons.healing, oa.diagnosisList ?? [], ob.diagnosisList ?? []));
    sections.add(_Section.list('Lab tests', Icons.biotech, oa.labTestsRequested ?? [], ob.labTestsRequested ?? []));
    sections.add(_Section.medicines(a.medicines, b.medicines));
    return sections;
  }

  // ---------------------------------------------------------------------------
  // Rendering
  // ---------------------------------------------------------------------------

  Widget _buildSection(_Section section) {
    return Card(
      margin: const EdgeInsets.only(top: 12),
      child: Padding(
        padding: const EdgeInsets.all(12),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Icon(section.icon, size: 20, color: Theme.of(context).primaryColor),
                const SizedBox(width: 8),
                Expanded(
                  child: Text(section.title,
                      style: const TextStyle(fontWeight: FontWeight.bold, fontSize: 16)),
                ),
                if (section.diffCount > 0)
                  ScanInfoChip('${section.diffCount} differ', icon: Icons.difference, color: Colors.amber),
              ],
            ),
            const SizedBox(height: 8),
            if (section.listA != null)
              _buildListComparison(section.listA!, section.listB!)
            else if (section.medicinePairs != null)
              ..._buildMedicineComparison(section.medicinePairs!)
            else
              for (final row in section.rows)
                if (!_onlyDifferences || !row.isSame) _buildFieldRow(row),
          ],
        ),
      ),
    );
  }

  Widget _buildFieldRow(_FieldRow row) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Text(row.label, style: TextStyle(fontSize: 12, color: Colors.grey[700])),
              if (!row.isSame) ...[
                const SizedBox(width: 6),
                Text('≠ differs',
                    style: TextStyle(fontSize: 11, fontWeight: FontWeight.bold, color: Colors.amber.shade900)),
              ],
            ],
          ),
          const SizedBox(height: 2),
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(child: _valueBox(_show(row.a), highlight: !row.isSame)),
              const SizedBox(width: 8),
              Expanded(child: _valueBox(_show(row.b), highlight: !row.isSame)),
            ],
          ),
        ],
      ),
    );
  }

  Widget _valueBox(String text, {required bool highlight, String? marker}) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 6),
      decoration: BoxDecoration(
        color: highlight ? _diffColor : Colors.grey.shade100,
        borderRadius: BorderRadius.circular(6),
        border: Border.all(color: highlight ? _diffBorder : Colors.grey.shade300),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(text, style: const TextStyle(fontSize: 13)),
          if (marker != null)
            Text(marker,
                style: TextStyle(fontSize: 10, fontWeight: FontWeight.bold, color: Colors.amber.shade900)),
        ],
      ),
    );
  }

  /// Two columns; an item the other scan did not read is highlighted.
  Widget _buildListComparison(List<String> a, List<String> b) {
    final normA = a.map(_norm).toSet(), normB = b.map(_norm).toSet();
    Widget column(List<String> items, Set<String> other) {
      final visible = items.where((i) => !_onlyDifferences || !other.contains(_norm(i))).toList();
      if (visible.isEmpty) {
        return _valueBox(items.isEmpty ? 'None read' : 'Same as other scan', highlight: false);
      }
      return Column(
        children: [
          for (final item in visible)
            Padding(
              padding: const EdgeInsets.only(bottom: 4),
              child: _valueBox(item,
                  highlight: !other.contains(_norm(item)),
                  marker: other.contains(_norm(item)) ? null : 'Only in this scan'),
            ),
        ],
      );
    }

    return Row(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Expanded(child: column(a, normB)),
        const SizedBox(width: 8),
        Expanded(child: column(b, normA)),
      ],
    );
  }

  List<Widget> _buildMedicineComparison(List<_MedicinePair> pairs) {
    final widgets = <Widget>[];
    for (final pair in pairs) {
      if (_onlyDifferences && pair.isSame) continue;
      final title = pair.a?.name ?? pair.b!.name;
      widgets.add(Container(
        margin: const EdgeInsets.only(bottom: 10),
        padding: const EdgeInsets.all(8),
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(8),
          border: Border.all(color: pair.isSame ? Colors.grey.shade300 : _diffBorder),
        ),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                const Icon(Icons.medication, size: 18),
                const SizedBox(width: 6),
                Expanded(child: Text(title, style: const TextStyle(fontWeight: FontWeight.bold))),
                if (pair.a == null || pair.b == null)
                  ScanInfoChip(pair.a == null ? 'Only in later scan' : 'Only in earlier scan',
                      icon: Icons.error_outline, color: Colors.amber),
              ],
            ),
            const SizedBox(height: 6),
            for (final row in pair.rows)
              if (!_onlyDifferences || !row.isSame) _buildFieldRow(row),
          ],
        ),
      ));
    }
    if (widgets.isEmpty) {
      widgets.add(_valueBox(pairs.isEmpty ? 'No medicines read' : 'Same in both scans', highlight: false));
    }
    return widgets;
  }
}

class _FieldRow {
  final String label;
  final String? a;
  final String? b;

  _FieldRow(this.label, this.a, this.b);

  bool get isSame => _PrescriptionCompareScreenState._same(a, b);
}

class _MedicinePair {
  final MedicineDetail? a;
  final MedicineDetail? b;

  _MedicinePair(this.a, this.b);

  List<_FieldRow> get rows => [
        _FieldRow('Name', a?.name, b?.name),
        _FieldRow('Generic', a?.genericName, b?.genericName),
        _FieldRow('Strength', a?.dosage, b?.dosage),
        _FieldRow('Frequency', a?.frequency, b?.frequency),
        _FieldRow('Duration', a?.duration, b?.duration),
        _FieldRow('Timing', a?.timing, b?.timing),
      ];

  bool get isSame => a != null && b != null && rows.every((r) => r.isSame);
  int get diffCount => (a == null || b == null) ? 1 : rows.where((r) => !r.isSame).length;
}

class _Section {
  final String title;
  final IconData icon;
  final List<_FieldRow> rows;
  final List<String>? listA;
  final List<String>? listB;
  final List<_MedicinePair>? medicinePairs;

  _Section(this.title, this.icon, this.rows)
      : listA = null,
        listB = null,
        medicinePairs = null;

  _Section.list(this.title, this.icon, List<String> a, List<String> b)
      : rows = const [],
        listA = a,
        listB = b,
        medicinePairs = null;

  _Section.medicines(List<MedicineDetail> a, List<MedicineDetail> b)
      : title = 'Medicines',
        icon = Icons.medication,
        rows = const [],
        listA = null,
        listB = null,
        medicinePairs = _pairMedicines(a, b);

  int get diffCount {
    if (listA != null) {
      final na = listA!.map(_PrescriptionCompareScreenState._norm).toSet();
      final nb = listB!.map(_PrescriptionCompareScreenState._norm).toSet();
      return na.difference(nb).length + nb.difference(na).length;
    }
    if (medicinePairs != null) {
      return medicinePairs!.fold(0, (sum, p) => sum + p.diffCount);
    }
    return rows.where((r) => !r.isSame).length;
  }

  /// Pairs the same medicine across scans: by generic name when both read one, else by the first
  /// word of the brand name ("Dolo" ↔ "Dolo 650"). Unpaired medicines are listed alone.
  static List<_MedicinePair> _pairMedicines(List<MedicineDetail> a, List<MedicineDetail> b) {
    String? generic(MedicineDetail m) {
      final g = _PrescriptionCompareScreenState._norm(m.genericName);
      return (g.isEmpty || g.startsWith('unable')) ? null : g;
    }

    String firstWord(MedicineDetail m) =>
        _PrescriptionCompareScreenState._norm(m.name).split(' ').first;

    bool matches(MedicineDetail x, MedicineDetail y) {
      final gx = generic(x), gy = generic(y);
      if (gx != null && gy != null) return gx == gy;
      return firstWord(x) == firstWord(y);
    }

    final remaining = List<MedicineDetail>.from(b);
    final pairs = <_MedicinePair>[];
    for (final ma in a) {
      final index = remaining.indexWhere((mb) => matches(ma, mb));
      if (index >= 0) {
        pairs.add(_MedicinePair(ma, remaining.removeAt(index)));
      } else {
        pairs.add(_MedicinePair(ma, null));
      }
    }
    pairs.addAll(remaining.map((mb) => _MedicinePair(null, mb)));
    return pairs;
  }
}
